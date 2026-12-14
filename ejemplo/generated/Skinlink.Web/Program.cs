var builder = WebApplication.CreateBuilder(args);
// HARIA-WEB: CONFIGURATION BASE
builder.Configuration.Sources.Insert(0, new Microsoft.Extensions.Configuration.Json.JsonConfigurationSource { Path = "appsettings.Haria.json", Optional = false, ReloadOnChange = true, FileProvider = builder.Environment.ContentRootFileProvider });

// Add services to the container.
builder.Services.AddControllersWithViews();
// HARIA-WEB: FILE STORAGE
builder.Services.Configure<Skinlink.Web.Utils.Files.HariaWebFileOptions>(builder.Configuration.GetSection("HariaWeb:Files"));
builder.Services.AddScoped<Skinlink.Web.Utils.Files.IWebFileStorage, Skinlink.Web.Utils.Files.HariaWebFileStorage>();
// HARIA-WEB: LOCALIZATION SERVICES
Skinlink.Web.Utils.Localization.HariaWebLocalization.AddHariaWebLocalization(builder.Services, builder.Configuration);
// HARIA-WEB: USER SESSION SERVICES
Skinlink.Web.Utils.Security.HariaWebClassSession.AddHariaWebClassSession(builder.Services);
// HARIA-WEB: SECURITY BEGIN
Skinlink.Web.Configuration.HariaApplicationRegistration.AddHariaApplication(builder.Services, builder.Configuration, builder.Environment);
var autenticacion = builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(cookie =>
    {
        cookie.LoginPath = "/Account/Login";
        cookie.AccessDeniedPath = "/Account/AccessDenied";
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.Cookie.SameSite = SameSiteMode.Lax;
        cookie.SlidingExpiration = true;
    });
// El inicio de sesión con Google solo se activa si están configuradas las claves (user secrets);
// sin ellas la web funciona con correo y contraseña.
var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    autenticacion.AddGoogle(google =>
    {
        google.ClientId = googleClientId;
        google.ClientSecret = googleClientSecret;
        google.SignInScheme = Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme;
    });
}
builder.Services.AddAuthorization();
// HARIA-WEB: SECURITY END

var app = builder.Build();
// HARIA-WEB: LOCALIZATION MIDDLEWARE
app.UseRequestLocalization();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/ErrorStatus", "?code={0}");

app.UseHttpsRedirection();
// HARIA-WEB: USER SESSION MIDDLEWARE
app.UseSession();
// Uploaded files under wwwroot are PUBLIC. Use separate authorized storage for private documents.
Skinlink.Web.Utils.Files.HariaWebUploadApplicationExtensions.UseHariaWebUploads(app);
app.UseRouting();

// HARIA-WEB: SECURITY MIDDLEWARE BEGIN
app.UseAuthentication();
// HARIA-WEB: SECURITY MIDDLEWARE END
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();