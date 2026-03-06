using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UTM_marcket.Application;
using UTM_marcket.Application.CLI;
using UTM_marcket.Core.Entities;
using UTM_marcket.Core.Repositories;
using UTM_marcket.Core.UseCases;
using UTM_marcket.Infrastructure;

// .NET 10: Hosting simplificado con HostApplicationBuilder
var builder = Host.CreateApplicationBuilder(args);

// Configuración de User Secrets (se carga automáticamente si el entorno es Development)
// builder.Configuration.AddUserSecrets<Program>(); // Ya manejado internamente por CreateApplicationBuilder

// Registro de Servicios (DI) usando la infraestructura de persistencia SOLID
builder.Services.AddInfrastructure(builder.Configuration);

// Registro de Casos de Uso (Application Layer)
builder.Services.AddScoped<IGetAllProductsUseCase, GetAllProductsUseCaseImpl>();
builder.Services.AddScoped<IGetProductByIdUseCase, GetProductByIdUseCaseImpl>();
builder.Services.AddScoped<IFindProductsUseCase, FindProductsUseCaseImpl>();
builder.Services.AddScoped<ICreateProductUseCase, CreateProductUseCaseImpl>();
builder.Services.AddScoped<IUpdateProductUseCase, UpdateProductUseCaseImpl>();
builder.Services.AddScoped<IUpdateProductStockUseCase, UpdateProductStockUseCaseImpl>();
builder.Services.AddScoped<ILowStockAlertUseCase, LowStockAlertUseCaseImpl>();

builder.Services.AddScoped<IFetchAllSalesUseCase, FetchAllSalesUseCaseImpl>();
builder.Services.AddScoped<IFetchSaleByIdUseCase, FetchSaleByIdUseCaseImpl>();
builder.Services.AddScoped<IFetchSalesByFilterUseCase, FetchSalesByFilterUseCaseImpl>();
builder.Services.AddScoped<ICreateSaleUseCase, CreateSaleUseCaseImpl>();
builder.Services.AddScoped<IUpdateSaleStatusUseCase, UpdateSaleStatusUseCaseImpl>();

// Customer Use Cases (Clean Architecture)
builder.Services.AddScoped<IGetAllCustomersUseCase, GetAllCustomersUseCaseImpl>();
builder.Services.AddScoped<IGetCustomerByIdUseCase, GetCustomerByIdUseCaseImpl>();
builder.Services.AddScoped<IGetCustomerByEmailUseCase, GetCustomerByEmailUseCaseImpl>();
builder.Services.AddScoped<ICreateCustomerUseCase, CreateCustomerUseCaseImpl>();
builder.Services.AddScoped<IUpdateCustomerUseCase, UpdateCustomerUseCaseImpl>();
builder.Services.AddScoped<IDeactivateCustomerUseCase, DeactivateCustomerUseCaseImpl>();

builder.Services.AddSingleton<IDataService, SqlDataService>();

using var host = builder.Build();

// Punto de entrada asíncrono optimizado
await host.StartAsync();

Console.WriteLine(System.Text.Encoding.UTF8.GetString(CliOrchestrator.WelcomeMessage));

bool exit = false;
while (!exit)
{
    Console.WriteLine(CliOrchestrator.MainMenuArt);
    Console.Write("Select an option: ");
    string? option = Console.ReadLine();

    // Resolver servicios dentro de un scope manual para respetar el ciclo de vida Scoped
    using (var scope = host.Services.CreateScope())
    {
        var services = scope.ServiceProvider;

        try
        {
            switch (option)
            {
                case "1":
                    {
                        var getAllUseCase = services.GetRequiredService<IGetAllProductsUseCase>();
                        Console.WriteLine("\n--- Todos los Productos ---");
                        await foreach (var product in getAllUseCase.ExecuteAsync())
                        {
                            CliOrchestrator.DisplayProduct(product);
                        }
                    }
                    break;

                case "2":
                    {
                        var getByIdUseCase = services.GetRequiredService<IGetProductByIdUseCase>();
                        int id = CliOrchestrator.PromptInt("Ingrese el ID del Producto");
                        var productById = await getByIdUseCase.ExecuteAsync(id);
                        if (productById != null)
                            CliOrchestrator.DisplayProduct(productById);
                        else
                            Console.WriteLine($"[-] Producto con ID {id} no encontrado.");
                    }
                    break;

                case "3":
                    {
                        var createUseCase = services.GetRequiredService<ICreateProductUseCase>();
                        Console.WriteLine("\n--- Registrar Nuevo Producto ---");
                        var newProduct = CliOrchestrator.CaptureProduct();
                        int newId = await createUseCase.ExecuteAsync(newProduct);
                        Console.WriteLine($"[+] Producto registrado con ID: {newId}");
                    }
                    break;

                case "4":
                    {
                        var lowStockUseCase = services.GetRequiredService<ILowStockAlertUseCase>();
                        int threshold = CliOrchestrator.PromptPositiveInt("Ingrese el umbral de stock (Threshold)");
                        Console.WriteLine("\n--- Productos con Bajo Inventario ---");
                        bool hasLowStock = false;
                        await foreach (var p in lowStockUseCase.GetLowStockProductsAsync(threshold))
                        {
                            hasLowStock = true;
                            CliOrchestrator.DisplayProduct(p);
                        }
                        if (!hasLowStock) Console.WriteLine("No hay productos bajo el umbral.");
                    }
                    break;

                case "5":
                    {
                        var getAllCustomersUseCase = services.GetRequiredService<IGetAllCustomersUseCase>();
                        Console.WriteLine("\n--- Todos los Clientes ---");
                        await foreach (var customer in getAllCustomersUseCase.ExecuteAsync())
                        {
                            CliOrchestrator.DisplayCustomer(customer);
                        }
                    }
                    break;

                case "6":
                    {
                        var getCustomerByIdUseCase = services.GetRequiredService<IGetCustomerByIdUseCase>();
                        int customerId = CliOrchestrator.PromptInt("Ingrese el ID del Cliente");
                        var customerById = await getCustomerByIdUseCase.ExecuteAsync(customerId);
                        if (customerById != null)
                            CliOrchestrator.DisplayCustomer(customerById);
                        else
                            Console.WriteLine($"[-] Cliente con ID {customerId} no encontrado.");
                    }
                    break;

                case "7":
                    {
                        var createCustomerUseCase = services.GetRequiredService<ICreateCustomerUseCase>();
                        Console.WriteLine("\n--- Registrar Nuevo Cliente ---");
                        var newCustomer = CliOrchestrator.CaptureCustomer();
                        int newCustomerId = await createCustomerUseCase.ExecuteAsync(newCustomer);
                        Console.WriteLine($"[+] Cliente registrado con ID: {newCustomerId}");
                    }
                    break;

                case "8":
                    {
                        var fetchSalesByFilterUseCase = services.GetRequiredService<IFetchSalesByFilterUseCase>();
                        Console.WriteLine("\n--- Consultar Ventas por Fecha ---");
                        DateTime startDate = CliOrchestrator.PromptDateTime("Fecha de inicio");
                        DateTime endDate = CliOrchestrator.PromptDateTime("Fecha de fin");
                        var filter = new SaleFilter(StartDate: startDate, EndDate: endDate);
                        await foreach (var sale in fetchSalesByFilterUseCase.ExecuteAsync(filter))
                        {
                            CliOrchestrator.DisplaySale(sale);
                        }
                    }
                    break;

                case "9":
                    {
                        var fetchSaleByIdUseCase = services.GetRequiredService<IFetchSaleByIdUseCase>();
                        int saleId = CliOrchestrator.PromptInt("Ingrese el Folio de la Venta");
                        var sale = await fetchSaleByIdUseCase.ExecuteAsync(saleId);
                        if (sale != null)
                            CliOrchestrator.DisplaySale(sale);
                        else
                            Console.WriteLine($"[-] Venta con Folio {saleId} no encontrada.");
                    }
                    break;

                case "10":
                    {
                        var createSaleUseCase = services.GetRequiredService<ICreateSaleUseCase>();
                        Console.WriteLine("\n--- Registrar Nueva Venta ---");
                        var newSale = CliOrchestrator.CaptureSale();
                        var createdSale = await createSaleUseCase.ExecuteAsync(newSale);
                        Console.WriteLine($"[+] Venta registrada con Folio: {createdSale.Folio} (ID: {createdSale.SaleID})");
                    }
                    break;

                case "0":
                    exit = true;
                    break;

                default:
                    Console.WriteLine("[-] Opción inválida.");
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[-] Error: {ex.Message}");
        }
    }

    if (!exit)
    {
        Console.WriteLine("\nPress any key to return to the menu...");
        Console.ReadKey();
        Console.Clear();
    }
}

Console.WriteLine("Goodbye!");
await host.StopAsync();
