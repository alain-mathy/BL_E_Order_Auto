using BL_E_Order_Auto.Client.Pages;
using BL_E_Order_Auto.Client.Services;
using BL_E_Order_Auto.Components;
using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Security;
using BL_E_Order_Auto.Services;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = true;
    })
    .AddCircuitOptions(options => options.DetailedErrors = true)
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization(options =>
    {
        options.SerializeAllClaims = true;
    });

// Critical Blazor Auto State Serialization Service
builder.Services.AddCascadingAuthenticationState();

// Database Context Configuration (SQL Server)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")),
    ServiceLifetime.Transient);

// Custom Security Services Dependency Injection
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

// Register HttpContextAccessor to allow access to HttpContext inside services
builder.Services.AddHttpContextAccessor();

// Register the ServerAuthService under the shared IAuthService contract
builder.Services.AddScoped<IAuthService, ServerAuthService>();
builder.Services.AddScoped<IUserService, ServerUserService>();
builder.Services.AddScoped<ICategoryService, ServerCategoryService>();
builder.Services.AddScoped<IProductService, ServerProductService>();
builder.Services.AddScoped<IPromotionService, ServerPromotionService>();
builder.Services.AddScoped<IImageUploadService, ServerCloudinaryImageUploadService>();
builder.Services.AddScoped<ICartService, ServerCartService>();
builder.Services.AddScoped<IOrderService, ServerOrderService>();
builder.Services.AddScoped<IPickupPointService, ServerPickupPointService>();
builder.Services.AddScoped<IEmailService, ServerMigaduEmailService>();
builder.Services.AddScoped<IWishlistService, ServerWishlistService>();
builder.Services.AddScoped<IDashboardService, ServerDashboardService>();
builder.Services.AddScoped<IAISearchService, ServerGeminiIASearchService>();
builder.Services.AddScoped<IPromoCodeService, ServerPromoCodeService>();
builder.Services.AddScoped<IDeliveryService, ServerDeliveryService>();
builder.Services.AddScoped<IReviewService, ServerReviewService>();
builder.Services.AddHostedService<BirthdayPromoBackgroundService>();

builder.Services.AddScoped<ToastService>();

builder.Services.AddScoped(sp =>
{
    var nav = sp.GetRequiredService<NavigationManager>();
    return new HttpClient { BaseAddress = new Uri(nav.BaseUri) };
});

// Replace or enrich the baseline Blazor authentication registration:
builder.Services.AddScoped<AuthenticationStateProvider, PersistingServerAuthenticationStateProvider>();


// Custom Authentication and Cookie Configuration
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "CustomAuthType";
    options.DefaultSignInScheme = "CustomAuthType";
    options.DefaultChallengeScheme = "CustomAuthType";
})
    .AddCookie("CustomAuthType", options =>
    {
        options.Cookie.Name = "BL_E_Order_Auth";
        options.Cookie.HttpOnly = true; // Security: Inaccessible via JavaScript (XSS Protection)
        options.Cookie.SameSite = SameSiteMode.Lax; // Required for reliable cross-project Blazor Auto state transition
        options.LoginPath = "/login"; // UI login route redirect
        options.AccessDeniedPath = "/"; // UI access denied redirect
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // Custom API behavior to prevent UI redirection on API endpoints
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            }
            else
            {
                context.Response.Redirect(context.RedirectUri);
            }
            return Task.CompletedTask;
        };
    });

// Critical Blazor Auto State Serialization Service
builder.Services.AddCascadingAuthenticationState();

// Core Framework Services
builder.Services.AddAuthorization();
builder.Services.AddControllers();

builder.Services.AddHttpClient();

// OpenAPI Generation (Required for Scalar in .NET 9+)
builder.Services.AddOpenApi();

builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    // Expose the OpenAPI document endpoint (openapi.json)
    app.MapOpenApi();

    // Map the interactive Scalar API documentation UI
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("Collect & Go API Reference")
               .WithTheme(ScalarTheme.DeepSpace)
               .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();
// Authentication must always be called before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BL_E_Order_Auto.Client._Imports).Assembly);

app.Run();

