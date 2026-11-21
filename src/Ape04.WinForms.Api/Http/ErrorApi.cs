using System.Text;

namespace Ape04.WinForms.Api.Http;

/// <summary>
/// Error ya interpretado: un mensaje claro en español para la persona usuaria
/// y los datos técnicos (HTTP, codigo, traceId) para el panel plegable.
/// </summary>
public sealed class ErrorApi
{
    public TipoError Tipo { get; init; }
    public int? Status { get; init; }
    public string? Codigo { get; init; }
    public string Mensaje { get; init; } = "";
    public string? DetalleServidor { get; init; }
    public string? Titulo { get; init; }
    public string? TraceId { get; init; }
    public string? Metodo { get; init; }
    public string? Ruta { get; init; }

    /// <summary>Errores de validación del servidor agrupados por campo (sin el prefijo "body.").</summary>
    public IReadOnlyDictionary<string, string> ErroresCampo { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>Indica si conviene ofrecer "Reintentar".</summary>
    public bool EsRecuperable => Tipo is TipoError.SinConexion or TipoError.TiempoAgotado
        or TipoError.ServicioNoDisponible or TipoError.Desconocido;

    public string TituloAmigable => Tipo switch
    {
        TipoError.NoAutenticado => "Sesión no válida",
        TipoError.SinPermiso => "Acción no permitida",
        TipoError.NoEncontrado => "No encontrado",
        TipoError.Conflicto => "Registro en conflicto",
        TipoError.Validacion => "Datos no válidos",
        TipoError.ServicioNoDisponible => "Servicio no disponible",
        TipoError.SinConexion => "Sin conexión",
        TipoError.TiempoAgotado => "Tiempo de espera agotado",
        TipoError.Cancelado => "Operación cancelada",
        _ => "Error inesperado"
    };

    /// <summary>Texto para "Detalles técnicos". Nunca incluye el token.</summary>
    public string DetalleTecnico()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"HTTP: {(Status?.ToString() ?? "sin respuesta")}");
        if (!string.IsNullOrWhiteSpace(Codigo)) sb.AppendLine($"Código: {Codigo}");
        if (!string.IsNullOrWhiteSpace(Titulo)) sb.AppendLine($"Título: {Titulo}");
        if (!string.IsNullOrWhiteSpace(DetalleServidor)) sb.AppendLine($"Detalle: {DetalleServidor}");
        if (!string.IsNullOrWhiteSpace(Metodo) || !string.IsNullOrWhiteSpace(Ruta))
            sb.AppendLine($"Petición: {Metodo} {Ruta}");
        if (!string.IsNullOrWhiteSpace(TraceId)) sb.AppendLine($"traceId: {TraceId}");
        sb.Append($"Tipo: {Tipo}");
        return sb.ToString();
    }

    public override string ToString() => $"{Mensaje} ({DetalleTecnicoCorto()})";

    public string DetalleTecnicoCorto() =>
        Status is null ? Tipo.ToString() :
        string.IsNullOrWhiteSpace(Codigo) ? $"HTTP {Status}" : $"HTTP {Status} · {Codigo}";
}
