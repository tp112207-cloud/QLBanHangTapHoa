using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using QLBanHang.Backend.BUS;
using QLBanHang.Backend.BUS.Services;
using QLBanHang.Shared.DTO;
using QLBanHang.Shared.DTO.Entities;
using QLBanHang.Web.Auth;
using QLBanHang.Web.Components;
using QLBanHang.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure Vietnamese display culture globally while keeping number parsing safe
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("vi-VN");

builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "QLBanHang.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Strict Scoped User Session (ZERO static state!)
builder.Services.AddScoped<BlazorUserSession>();
builder.Services.AddScoped<IUserSession>(sp => sp.GetRequiredService<BlazorUserSession>());

// UI Scoped Services
builder.Services.AddScoped<UiPreferenceState>();
builder.Services.AddScoped<ToastService>();

// Backend BUS + DAL DI (configured from appsettings.json ConnectionStrings:QLBanHangConnection)
builder.Services.AddQLBanHangBackend(builder.Configuration);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Minimal API Login endpoint (sets HttpOnly Cookie securely outside SignalR circuit)
app.MapPost("/api/auth/login", async (LoginRequest req, HttpContext ctx, NguoiDungBUS nguoiDungBus) =>
{
    try
    {
        string ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        if (ip == "::1") ip = "127.0.0.1";
        string ua = ctx.Request.Headers.UserAgent.ToString();
        if (string.IsNullOrWhiteSpace(ua)) ua = "Web Browser";
        if (ua.Length > 95) ua = ua.Substring(0, 95);

        NguoiDung user = nguoiDungBus.DangNhap(req?.Username, req?.Password, ip, ua);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.MaND.ToString()),
            new Claim(ClaimTypes.Name, user.TenDangNhap),
            new Claim("HoTen", user.HoTen ?? user.TenDangNhap),
            new Claim(ClaimTypes.Role, user.VaiTro)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await ctx.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(12) });

        return Results.Ok(new { ok = true, hoTen = user.HoTen, vaiTro = user.VaiTro });
    }
    catch (Exception ex)
    {
        return Results.Ok(new { ok = false, message = ex.Message });
    }
});

app.MapPost("/api/auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { ok = true });
});

app.MapGet("/account/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public record LoginRequest(string Username, string Password);
