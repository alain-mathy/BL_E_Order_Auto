using BL_E_Order_Auto.Client.Pages;
using BL_E_Order_Auto.Components;
using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization(options =>
    {
        options.SerializeAllClaims = true;
    });

// 1. Database Context Configuration (SQL Server)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Custom Security Services Dependency Injection
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();

// 3. Custom Authentication and Cookie Configuration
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

// 4. Critical Blazor Auto State Serialization Service
builder.Services.AddCascadingAuthenticationState();

// 5. Core Framework Services
builder.Services.AddAuthorization();
builder.Services.AddControllers();

// 6. OpenAPI Generation (Required for Scalar in .NET 9+)
builder.Services.AddOpenApi();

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
