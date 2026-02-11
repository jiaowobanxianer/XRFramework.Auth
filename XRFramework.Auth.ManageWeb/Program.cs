using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using XRFramework.Auth.ManageWeb.Auth;
using XRFramework.Auth.ManageWeb.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using XRFramework.Auth.ManageWeb.Models;

var builder = WebApplication.CreateBuilder(args);

// --- 1. 读取配置 ---
var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7001/";

var uiConfig = builder.Configuration.GetSection("UIConfig").Get<UIConfig>() ?? new UIConfig();
builder.Services.AddSingleton(uiConfig);

// --- 2. 基础组件服务 ---
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// --- 3. HTTP 客户端配置 ---
builder.Services.AddScoped<ProtectedLocalStorage>();
builder.Services.AddScoped<UserTokenContainer>();

builder.Services.AddScoped(sp =>
{
    var handler = new JwtAuthorizationHandler(
        sp.GetRequiredService<AuthenticationStateProvider>(),
        sp.GetRequiredService<UserTokenContainer>())
    {
        InnerHandler = new HttpClientHandler()
    };

    return new HttpClient(handler) { BaseAddress = new Uri(apiBaseUrl) };
});

// --- 4. 认证与授权核心 (关键修复) ---
builder.Services.AddAuthentication("ManualAuth")
    .AddCookie("ManualAuth");
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<AuthenticationStateProvider, SimpleAuthStateProvider>();

// --- 5. UI 服务 ---
builder.Services.AddMudServices();
builder.WebHost.UseStaticWebAssets();

var app = builder.Build();

// --- 6. 中间件管道 (顺序调整) ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();

// 必须在 Antiforgery 之前开启 Authentication，确保安全上下文已建立
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();