using BL_E_Order_Auto.Client.Security;
using BL_E_Order_Auto.Client.Services;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// 1. Core Framework Authorization Services
builder.Services.AddAuthorizationCore();

// 2. Register the Client Authentication State Provider to intercept server shared states
builder.Services.AddCascadingAuthenticationState();

// 3. Register the Client Authentication State Provider to intercept server shared states
builder.Services.AddScoped<AuthenticationStateProvider, PersistentClientAuthenticationStateProvider>();

// 4. Register the HttpClient pointing to the current host domain base address
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

// 5. Register the ClientAuthService under the shared IAuthService contract
builder.Services.AddScoped<IAuthService, ClientAuthService>();
builder.Services.AddScoped<IUserService, ClientUserService>();
builder.Services.AddScoped<ICategoryService, ClientCategoryService>();
builder.Services.AddScoped<IProductService, ClientProductService>();
builder.Services.AddScoped<IPromotionService, ClientPromotionService>();
builder.Services.AddScoped<IImageUploadService, ClientCloudinaryImageUploadService>();
builder.Services.AddScoped<ClientCartService>();
builder.Services.AddScoped<ICartService>(sp => sp.GetRequiredService<ClientCartService>());
builder.Services.AddScoped<IOrderService, ClientOrderService>();
builder.Services.AddScoped<IPickupPointService, ClientPickupPointService>();
builder.Services.AddScoped<IWishlistService, ClientWishlistService>();
builder.Services.AddScoped<IDashboardService, ClientDashboardService>();
builder.Services.AddScoped<IAddressService, ClientAddressService>();
builder.Services.AddScoped<IAISearchService, ClientAiSearchService>();
builder.Services.AddScoped<IPromoCodeService, ClientPromoCodeService>();
builder.Services.AddScoped<IDeliveryService, ClientDeliveryService>();
builder.Services.AddScoped<IReviewService, ClientReviewService>();

builder.Services.AddScoped<ToastService>();

await builder.Build().RunAsync();
