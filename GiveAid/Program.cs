using GiveAid.Web.Data;
using GiveAid.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC with Areas support (Admin and User modules)
builder.Services.AddControllersWithViews();

// Database: SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Services
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddSingleton<IImageUploadService, ImageUploadService>();
builder.Services.AddSingleton<IQrCodeService, QrCodeService>();
builder.Services.AddSingleton<IReceiptPdfService, ReceiptPdfService>();
builder.Services.AddScoped<FraudDetectionService>();
builder.Services.AddScoped<DonationAnalyzerService>();
// Re-checks the cookie against the database on every request so deactivated
// accounts (or accounts whose role changed) lose access immediately.
builder.Services.AddScoped<ActiveMemberValidator>();

// Cookie authentication. Admin and User logins use separate cookies,
// so the two modules never share a session.
builder.Services.AddAuthentication("UserScheme")
    .AddCookie("UserScheme", options =>
    {
        // The User area is the default area, so its URLs have no "/User" prefix.
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = "GiveAid.User";
        options.ExpireTimeSpan = TimeSpan.FromHours(4);
        options.Events.OnValidatePrincipal = ctx =>
            ctx.HttpContext.RequestServices.GetRequiredService<ActiveMemberValidator>()
               .ValidateAsync(ctx, "UserScheme");
    })
    .AddCookie("AdminScheme", options =>
    {
        options.LoginPath = "/Admin/Account/Login";
        options.AccessDeniedPath = "/Admin/Account/Login";
        options.Cookie.Name = "GiveAid.Admin";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.Events.OnValidatePrincipal = ctx =>
            ctx.HttpContext.RequestServices.GetRequiredService<ActiveMemberValidator>()
               .ValidateAsync(ctx, "AdminScheme");
    });

// Session storage (required by AddSession)
builder.Services.AddDistributedMemoryCache();

// Session holds the pending registration while its verification code is waiting
// and is used by the Contact page to limit how often a visitor can send a message.
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Create the database on first run and add the default data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SchemaUpgrader.EnsureProgramTables(db);       // rename legacy Programmes/ProgrammeInterests tables
    SchemaUpgrader.EnsureNgoApplications(db);     // add the review queue to older databases
    SchemaUpgrader.EnsureMemberQrColumns(db);     // add per-user QR donor codes & saved card summary
    SchemaUpgrader.EnsureDonationCardColumns(db); // add full card details to donation history
    SchemaUpgrader.EnsureCauseCampaignColumns(db); // add campaign image/goal columns to older databases
    SchemaUpgrader.EnsureCitiesTable(db);         // master city list for dropdowns
    DbSeeder.Seed(db);                            // admin account, causes, amount ranges, About pages

    if (app.Environment.IsDevelopment())
        DemoDataSeeder.Seed(db);              // fictional demo content (runs once)
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Root (non-area) template pages. Must be registered before the default
// route below, which always forces area=User and would otherwise turn
// /Home/Privacy into a 404 (the User Home controller has no Privacy action).
app.MapControllerRoute(
    name: "rootPrivacy",
    pattern: "Home/Privacy",
    defaults: new { area = "", controller = "Home", action = "Privacy" });

app.MapControllerRoute(
    name: "rootError",
    pattern: "Home/Error",
    defaults: new { area = "", controller = "Home", action = "Error" });

// Admin area routes
app.MapControllerRoute(
    name: "admin",
    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}",
    defaults: new { area = "Admin" });

// Short link inside every member's QR code: /d/<donor code>
app.MapControllerRoute(
    name: "quickdonate",
    pattern: "d/{code}",
    defaults: new { area = "User", controller = "Donate", action = "Quick" });

// User area routes. This is the public site, so it is the default.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}",
    defaults: new { area = "User" });

@app.Run();