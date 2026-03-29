using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nytrova;
using Nytrova.Components;
using Nytrova.Components.Account;
using Nytrova.Data;
using Nytrova.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(
    options => options.UseSqlServer(connectionString),
    contextLifetime: ServiceLifetime.Scoped,
    optionsLifetime: ServiceLifetime.Singleton);
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequiredLength = 6;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/login";
});

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

builder.Services.AddScoped<MockItineraryService>();
builder.Services.AddScoped<IPlanService, PlanService>();
builder.Services.AddScoped<IPlanRequestService, PlanRequestService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/Account/Login", (HttpContext ctx) =>
{
    var ret = ctx.Request.Query["ReturnUrl"].FirstOrDefault()
              ?? ctx.Request.Query["returnUrl"].FirstOrDefault();
    if (string.IsNullOrEmpty(ret))
    {
        return Results.Redirect(ctx.Request.PathBase + "/login");
    }

    return Results.Redirect(ctx.Request.PathBase + $"/login?ReturnUrl={Uri.EscapeDataString(ret)}");
});

app.MapGet("/Account/Register", (HttpContext ctx) => Results.Redirect(ctx.Request.PathBase + "/register"));

app.MapGet("/favicon.ico", (HttpContext ctx) =>
    Results.Redirect(ctx.Request.PathBase + "/images/branding/nytrova-icon.svg", permanent: false));
app.MapGet("/favicon.png", (HttpContext ctx) =>
    Results.Redirect(ctx.Request.PathBase + "/images/branding/nytrova-icon.svg", permanent: false));

app.MapGet("/browse", (HttpContext ctx) => Results.Redirect(ctx.Request.PathBase + "/tonight/browse"));

app.MapGet("/error", (HttpContext ctx) => Results.Redirect(ctx.Request.PathBase + "/Error", permanent: false));

app.MapGet("/robots.txt", (HttpContext ctx, IConfiguration cfg) =>
{
    var pathBase = (ctx.Request.PathBase.Value ?? "").TrimEnd('/');
    var configured = cfg["Seo:PublicOrigin"]?.Trim().TrimEnd('/');
    var siteRoot = !string.IsNullOrEmpty(configured)
        ? configured + pathBase
        : $"{ctx.Request.Scheme}://{ctx.Request.Host}{pathBase}";

    static string DisallowPrefix(string pb, string route)
    {
        route = route.StartsWith('/') ? route : "/" + route;
        return string.IsNullOrEmpty(pb) ? route : pb + route;
    }

    var sb = new StringBuilder();
    sb.AppendLine("User-agent: *");
    sb.AppendLine("Allow: /");
    foreach (var route in new[] { "/dashboard", "/profile", "/tonight", "/requests", "/admin", "/Account" })
    {
        sb.Append("Disallow: ");
        sb.AppendLine(DisallowPrefix(pathBase, route));
    }

    sb.Append("Sitemap: ");
    sb.AppendLine(siteRoot.TrimEnd('/') + "/sitemap.xml");
    return Results.Text(sb.ToString(), "text/plain; charset=utf-8");
});

app.MapGet("/sitemap.xml", (HttpContext ctx, IConfiguration cfg) =>
{
    var pathBase = (ctx.Request.PathBase.Value ?? "").TrimEnd('/');
    var configured = cfg["Seo:PublicOrigin"]?.Trim().TrimEnd('/');
    var siteRoot = !string.IsNullOrEmpty(configured)
        ? configured + pathBase
        : $"{ctx.Request.Scheme}://{ctx.Request.Host}{pathBase}";
    siteRoot = siteRoot.TrimEnd('/');

    static XElement UrlEl(string loc, string changefreq, string priority)
    {
        return new XElement(
            "{http://www.sitemaps.org/schemas/sitemap/0.9}url",
            new XElement("{http://www.sitemaps.org/schemas/sitemap/0.9}loc", loc),
            new XElement("{http://www.sitemaps.org/schemas/sitemap/0.9}changefreq", changefreq),
            new XElement("{http://www.sitemaps.org/schemas/sitemap/0.9}priority", priority));
    }

    var urls = new[]
    {
        (Path: "/", Freq: "weekly", Priority: "1.0"),
        (Path: "/about", Freq: "monthly", Priority: "0.8"),
        (Path: "/how-it-works", Freq: "monthly", Priority: "0.8"),
        (Path: "/login", Freq: "monthly", Priority: "0.5"),
        (Path: "/register", Freq: "monthly", Priority: "0.5")
    };

    var ns = XNamespace.Get("http://www.sitemaps.org/schemas/sitemap/0.9");
    var root = new XElement(ns + "urlset",
        urls.Select(u => UrlEl(siteRoot + u.Path, u.Freq, u.Priority)));

    var doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), root);
    using var ms = new MemoryStream();
    var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), OmitXmlDeclaration = false, Indent = true };
    using (var xw = XmlWriter.Create(ms, settings))
    {
        doc.Save(xw);
    }

    return Results.Bytes(ms.ToArray(), "application/xml");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();
app.MapNytrovaAccountEndpoints();

using (var scope = app.Services.CreateScope())
{
    var startupLogger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    try
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }
    catch (Exception ex)
    {
        startupLogger.LogError(ex, "Nytrova database seed failed. Demo data may be incomplete; the application will continue to run.");
    }
}

app.Run();
