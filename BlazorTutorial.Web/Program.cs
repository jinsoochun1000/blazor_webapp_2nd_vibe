using System.Security.Claims;
using BlazorTutorial.Application.Interfaces;
using BlazorTutorial.Infrastructure;
using BlazorTutorial.Web.Components;
using BlazorTutorial.Web.Hubs;
using BlazorTutorial.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MudBlazor;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Blazor Web App (SSR + Interactive Server)
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// 2. MudBlazor UI 서비스 및 스낵바 기본 설정
builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomRight;
    config.SnackbarConfiguration.PreventDuplicates = false;
    config.SnackbarConfiguration.NewestOnTop = true;
    config.SnackbarConfiguration.ShowCloseIcon = true;
    config.SnackbarConfiguration.VisibleStateDuration = 4000;
});

// 3. SignalR 실시간 메시징
builder.Services.AddSignalR();

// 4. 쿠키 기반 인증 및 Claims 권한 체계 구성 (시작 페이지: /login)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SmartFactory.BlazorTutorial.Auth";
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();

// 5. Infrastructure 계층 (Oracle EF Core 10 + Dapper) 등록
builder.Services.AddInfrastructureServices(builder.Configuration);

// 6. Presentation ViewModel 계층 등록
builder.Services.AddScoped<DashboardViewModel>();
builder.Services.AddScoped<AssetManagementViewModel>();
builder.Services.AddScoped<WorkOrderViewModel>();
builder.Services.AddScoped<TelemetryViewModel>();
builder.Services.AddScoped<TutorialLabViewModel>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// 쿠키 발급용 로그인 엔드포인트 (SSR Form POST)
app.MapPost("/auth/login", async (
    HttpContext httpContext,
    IAuthService authService,
    [FromForm] string loginId,
    [FromForm] string password,
    [FromForm] string? returnUrl) =>
{
    var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
    var (success, message, user) = await authService.AuthenticateAsync(loginId, password, ip);

    if (!success || user is null)
    {
        var encodedError = Uri.EscapeDataString(message);
        var encodedId = Uri.EscapeDataString(loginId ?? string.Empty);
        return Results.Redirect($"/login?error={encodedError}&loginId={encodedId}");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
        new(ClaimTypes.Name, user.UserName),
        new("LoginId", user.LoginId),
        new(ClaimTypes.Email, user.Email),
        new("Department", user.DepartmentName ?? "스마트제조본부"),
        new("Position", user.Position ?? "엔지니어")
    };

    foreach (var role in user.Roles)
    {
        claims.Add(new Claim(ClaimTypes.Role, role));
    }

    foreach (var roleName in user.RoleNames)
    {
        claims.Add(new Claim("RoleName", roleName));
    }

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

    var targetUrl = !string.IsNullOrWhiteSpace(returnUrl) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("/login")
        ? returnUrl
        : "/dashboard";

    return Results.Redirect(targetUrl);
}).DisableAntiforgery();

// 로그아웃 엔드포인트
app.MapGet("/auth/logout", async (HttpContext httpContext, IAuthService authService) =>
{
    var userIdStr = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
    var userName = httpContext.User.Identity?.Name;
    if (long.TryParse(userIdStr, out var uid))
    {
        await authService.LogLogoutAsync(uid, userName, httpContext.Connection.RemoteIpAddress?.ToString());
    }

    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapStaticAssets();
app.MapHub<FactoryHub>("/hubs/factory");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
