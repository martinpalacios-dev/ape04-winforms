using System.Text.Json;

namespace Ape04.WinForms.Api.Configuracion;

/// <summary>
/// Configuración del cliente. Solo contiene la URL pública de NGINX: nunca
/// contraseñas, tokens ni el secreto del cliente OAuth (lo inyecta NGINX).
/// Prioridad: variable de entorno APE04_API_URL, luego appsettings.json
/// junto al ejecutable y, por último, el valor por defecto.
/// </summary>
public sealed class ApiConfig
{
    public const string UrlPorDefecto = "http://127.0.0.1:8090";
    public const string VariableEntorno = "APE04_API_URL";

    /// <summary>Tiempo máximo de cada petición.</summary>
    public static readonly TimeSpan TiempoEspera = TimeSpan.FromSeconds(10);

    public Uri BaseUrl { get; }
    public string Origen { get; }

    private ApiConfig(Uri baseUrl, string origen)
    {
        BaseUrl = baseUrl;
        Origen = origen;
    }

    public static ApiConfig Cargar(string? carpetaBase = null)
    {
        var desdeEntorno = Environment.GetEnvironmentVariable(VariableEntorno);
        if (EsUrlValida(desdeEntorno, out var uriEntorno))
            return new ApiConfig(uriEntorno!, $"variable {VariableEntorno}");

        var carpeta = carpetaBase ?? AppContext.BaseDirectory;
        var archivo = Path.Combine(carpeta, "appsettings.json");
        if (File.Exists(archivo))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(archivo));
                if (doc.RootElement.TryGetProperty("ApiBaseUrl", out var valor) &&
                    EsUrlValida(valor.GetString(), out var uriArchivo))
                    return new ApiConfig(uriArchivo!, "appsettings.json");
            }
            catch (JsonException)
            {
                // Archivo mal formado: se usa el valor por defecto.
            }
        }

        return new ApiConfig(new Uri(UrlPorDefecto), "valor por defecto");
    }

    private static bool EsUrlValida(string? texto, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        if (!Uri.TryCreate(texto.Trim().TrimEnd('/'), UriKind.Absolute, out var u)) return false;
        if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps) return false;
        uri = u;
        return true;
    }
}
