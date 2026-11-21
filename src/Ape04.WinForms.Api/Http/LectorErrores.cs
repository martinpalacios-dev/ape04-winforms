using System.Text.Json;

namespace Ape04.WinForms.Api.Http;

/// <summary>
/// Lector tolerante del formato real de errores:
/// - Java y FastAPI: application/problem+json con type, title, status, detail, instance, codigo y traceId.
/// - Filtro de seguridad de Java y 404 de NGINX: solo {"title","status"}.
/// - 502 de NGINX: a veces HTML.
/// Si no hay detail o codigo cae en title; si no hay JSON cae en el código HTTP.
/// </summary>
public static class LectorErrores
{
    public static ErrorApi Leer(int status, string? cuerpo, string? metodo, string? ruta, bool esLogin = false)
    {
        string? detail = null, codigo = null, title = null, traceId = null;

        var texto = cuerpo?.Trim();
        if (!string.IsNullOrEmpty(texto) && texto.StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(texto);
                var raiz = doc.RootElement;
                detail = Cadena(raiz, "detail");
                codigo = Cadena(raiz, "codigo");
                title = Cadena(raiz, "title");
                traceId = Cadena(raiz, "traceId");
                // Respuesta OAuth2 estándar ante credenciales inválidas.
                codigo ??= Cadena(raiz, "error");
                detail ??= Cadena(raiz, "error_description");
            }
            catch (JsonException)
            {
                // Cuerpo no JSON (por ejemplo HTML de NGINX): se usa solo el estado HTTP.
            }
        }

        var tipo = Clasificar(status);
        var errores = tipo == TipoError.Validacion ? SepararErroresCampo(detail) : new Dictionary<string, string>();

        return new ErrorApi
        {
            Tipo = esLogin && status is 400 or 401 ? TipoError.NoAutenticado : tipo,
            Status = status,
            Codigo = codigo,
            DetalleServidor = detail,
            Titulo = title,
            TraceId = traceId,
            Metodo = metodo,
            Ruta = ruta,
            ErroresCampo = errores,
            Mensaje = MensajeAmigable(status, tipo, detail, title, esLogin, errores.Count)
        };
    }

    public static ErrorApi SinConexion(string? metodo, string? ruta, string? detalle) => new()
    {
        Tipo = TipoError.SinConexion,
        Mensaje = "No se pudo conectar con el servidor. Verifique que NGINX y los servicios estén en ejecución.",
        DetalleServidor = detalle,
        Metodo = metodo,
        Ruta = ruta
    };

    public static ErrorApi TiempoAgotado(string? metodo, string? ruta) => new()
    {
        Tipo = TipoError.TiempoAgotado,
        Mensaje = "El servidor tardó más de 10 segundos en responder. Intente de nuevo.",
        Metodo = metodo,
        Ruta = ruta
    };

    public static ErrorApi Cancelado(string? metodo, string? ruta) => new()
    {
        Tipo = TipoError.Cancelado,
        Mensaje = "La operación fue cancelada.",
        Metodo = metodo,
        Ruta = ruta
    };

    public static ErrorApi RespuestaInvalida(int status, string? metodo, string? ruta, string detalle) => new()
    {
        Tipo = TipoError.Desconocido,
        Status = status,
        Mensaje = "El servidor respondió con un formato inesperado.",
        DetalleServidor = detalle,
        Metodo = metodo,
        Ruta = ruta
    };

    private static TipoError Clasificar(int status) => status switch
    {
        401 => TipoError.NoAutenticado,
        403 => TipoError.SinPermiso,
        404 => TipoError.NoEncontrado,
        409 => TipoError.Conflicto,
        400 or 422 => TipoError.Validacion,
        502 or 503 or 504 => TipoError.ServicioNoDisponible,
        >= 500 => TipoError.ServicioNoDisponible,
        _ => TipoError.Desconocido
    };

    private static string MensajeAmigable(int status, TipoError tipo, string? detail, string? title, bool esLogin, int erroresCampo)
    {
        if (esLogin && status is 400 or 401)
            return "Usuario o contraseña incorrectos.";

        return tipo switch
        {
            TipoError.NoAutenticado => "Su sesión venció o no es válida. Inicie sesión de nuevo.",
            TipoError.SinPermiso => "Su rol no permite esta acción.",
            TipoError.NoEncontrado => Primero(detail, title == "Ruta no encontrada" ? "La ruta solicitada no existe en el servidor." : null)
                                      ?? "No se encontró el recurso.",
            TipoError.Conflicto => Primero(detail, title) ?? "El registro entra en conflicto con otro existente.",
            TipoError.Validacion => erroresCampo > 0
                ? "Revise los campos marcados."
                : Primero(detail, title) ?? "Los datos enviados no son válidos.",
            TipoError.ServicioNoDisponible => "El servicio no está disponible. Intente de nuevo en unos segundos.",
            _ => Primero(detail, title) ?? $"El servidor respondió con el código {status}."
        };
    }

    /// <summary>
    /// Convierte "body.documento: msg; body.nombre: msg" (FastAPI) o
    /// "chasis: msg" (Java) en un diccionario campo → mensaje.
    /// </summary>
    public static Dictionary<string, string> SepararErroresCampo(string? detail)
    {
        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(detail)) return resultado;

        foreach (var parte in detail.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var idx = parte.IndexOf(':');
            if (idx <= 0) continue;
            var campo = parte[..idx].Trim();
            if (campo.StartsWith("body.", StringComparison.OrdinalIgnoreCase)) campo = campo[5..];
            if (campo.Contains(' ')) continue; // no parece un nombre de campo
            var mensaje = parte[(idx + 1)..].Trim();
            if (campo.Length > 0 && !resultado.ContainsKey(campo)) resultado[campo] = mensaje;
        }
        return resultado;
    }

    private static string? Cadena(JsonElement raiz, string nombre) =>
        raiz.ValueKind == JsonValueKind.Object &&
        raiz.TryGetProperty(nombre, out var v) &&
        v.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(v.GetString())
            ? v.GetString()
            : null;

    private static string? Primero(params string?[] valores) =>
        valores.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
}
