using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Skinlink.Web.Utils.Security;

// Registro del inicio de sesión con Google, fuera del bloque de seguridad que regenera HARIA Web.
// Solo se activa si están configuradas las claves (user secrets); sin ellas la web funciona con correo y contraseña.
public static class AccesoGoogleRegistro
{
    public static void AddAccesoGoogle(IServiceCollection services, IConfiguration configuration)
    {
        var clientId = configuration["Authentication:Google:ClientId"];
        var clientSecret = configuration["Authentication:Google:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret)) return;

        services.AddAuthentication().AddGoogle(google =>
        {
            google.ClientId = clientId;
            google.ClientSecret = clientSecret;
            google.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        });
    }
}
