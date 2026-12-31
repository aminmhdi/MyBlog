using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using MyBlog.Application;
using MyBlog.Application.Posts;
using MyBlog.Domain.Entities;
using MyBlog.Infrastructure;
using MyBlog.Infrastructure.Files;
using MyBlog.Infrastructure.Persistence;
using MyBlog.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddApplication();
builder.Services.AddInfrastructure(config);

builder.Services.AddDefaultIdentity<User>(o => o.SignIn.RequireConfirmedAccount = true)
    .AddRoles<Role>()
    .AddEntityFrameworkStores<AppDbContext>();
// The default Identity UI hard-codes these to /Identity/Account/...
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.LogoutPath = "/Account/Logout";
    o.AccessDeniedPath = "/Account/AccessDenied";
});
// Re-check sign-ins every minute so locking a user or changing their role applies quickly (default is 30 minutes).
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

if (!string.IsNullOrEmpty(config["Authentication:Google:ClientId"]))
{
    builder.Services.AddAuthentication().AddGoogle(o =>
    {
        o.ClientId = config["Authentication:Google:ClientId"]!;
        o.ClientSecret = config["Authentication:Google:ClientSecret"]!;
    });
}

if (config["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath)).SetApplicationName("MyBlog");

builder.Services.AddAuthorizationBuilder().AddPolicy("AdminOnly", p => p.RequireRole(DbSeeder.AdminRole));
builder.Services.AddRazorPages(o =>
    {
        o.Conventions.AuthorizeAreaFolder("Admin", "/", "AdminOnly");
        // Serve /Identity/Account/... at /Account/...
        o.Conventions.AddAreaFolderRouteModelConvention("Identity", "/Account", page =>
        {
            foreach (var route in page.Selectors.Select(s => s.AttributeRouteModel!))
                route.Template = route.Template!["Identity/".Length..];
        });
    })
    .AddMvcOptions(o => o.Filters.Add<VisitTrackingFilter>());

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear(); // the app is only reachable through the reverse proxy on the compose network
    o.KnownProxies.Clear();
});

var app = builder.Build();

await InitializeDatabaseAsync(app);

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    // Not UseExceptionHandler("/Error"): that signs the user in again, which reads the database that may have just failed.
    app.UseExceptionHandler(error =>
    {
        error.Use((context, next) =>
        {
            context.Request.Path = "/Error";
            context.Request.Method = HttpMethods.Get; // so OnGet also runs when a form post failed
            return next(context);
        });
        error.UseRouting();
        error.UseEndpoints(e => e.MapRazorPages()); // a branch has its own, empty route table
    });
    app.UseHsts();
}

app.UseHttpsRedirection();

var uploads = app.Services.GetRequiredService<LocalFileStorage>().Root;
Directory.CreateDirectory(uploads);
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(uploads), RequestPath = "/uploads" });

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapGet("/about", () => Results.Redirect("/", permanent: true)); // the home page's old address
app.MapGet("/feed.xml", async (HttpRequest request, IPostService posts) =>
    Results.Text(RssFeed.Build($"{request.Scheme}://{request.Host}", await posts.GetFeedAsync()), "application/rss+xml", Encoding.UTF8));

app.Run();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            break;
        }
        catch (Exception ex) when (attempt < 10)
        {
            log.LogWarning(ex, "Database not ready (attempt {Attempt}/10), retrying in 5s", attempt);
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
    await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration["Seed:AdminEmail"], app.Configuration["Seed:AdminPassword"]);
}
