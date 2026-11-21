using System.Globalization;

namespace Ape04.WinForms.App.UI;

/// <summary>Formatos locales: fechas en hora local, dinero en USD y estados legibles.</summary>
public static class Formato
{
    private static readonly CultureInfo Usd = CultureInfo.GetCultureInfo("en-US");

    public static string Dinero(decimal valor) => "$" + valor.ToString("#,##0.00", Usd);

    /// <summary>precioAcordado llega como cadena o null (ventas FALLIDA): null se muestra "—".</summary>
    public static string Dinero(string? valor, string? moneda)
    {
        if (string.IsNullOrWhiteSpace(valor) ||
            !decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
            return "—";
        return string.IsNullOrWhiteSpace(moneda) || moneda == "USD"
            ? Dinero(d)
            : $"{d.ToString("#,##0.00", Usd)} {moneda}";
    }

    /// <summary>
    /// Convierte una fecha UTC a hora local dd/MM/yyyy HH:mm.
    /// ventas.fechaUTC trae "Z"; notificaciones.fechaUtc no la trae pero también es UTC.
    /// </summary>
    public static string FechaLocal(string? isoUtc)
    {
        if (string.IsNullOrWhiteSpace(isoUtc)) return "—";
        return DateTime.TryParse(isoUtc, CultureInfo.InvariantCulture,
                   DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var utc)
            ? utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
            : isoUtc;
    }

    public static string Hora(DateTime local) => local.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    public static string Duracion(TimeSpan t) =>
        t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"mm\:ss");

    public static string Notificacion(string estadoVenta, string notificacion) =>
        estadoVenta != "COMPLETADA" ? "No aplica"
        : notificacion switch
        {
            "ENVIADA" => "Enviada",
            "PENDIENTE" => "Pendiente de envío",
            _ => notificacion
        };

    /// <summary>Insignia de estado: símbolo + texto + color (nunca solo color).</summary>
    public static (string Texto, Color Fondo, Color Frente) InsigniaVehiculo(string? estado) => estado switch
    {
        "DISPONIBLE" => ("● Disponible", Tema.ExitoSuave, Tema.ExitoTexto),
        "RESERVADO" => ("◐ Reservado", Tema.AdvertenciaSuave, Tema.AdvertenciaTexto),
        "VENDIDO" => ("■ Vendido", Tema.GrisSuave, Tema.GrisTexto),
        _ => (estado ?? "—", Tema.GrisSuave, Tema.GrisTexto)
    };

    public static (string Texto, Color Fondo, Color Frente) InsigniaVenta(string? estado) => estado switch
    {
        "COMPLETADA" => ("✓ Completada", Tema.ExitoSuave, Tema.ExitoTexto),
        "PENDIENTE" => ("◷ Pendiente", Tema.AdvertenciaSuave, Tema.AdvertenciaTexto),
        "EN_REVISION" => ("◔ En revisión", Tema.AzulSuave, Tema.AzulTexto),
        "FALLIDA" => ("✕ Fallida", Tema.ErrorSuave, Tema.ErrorTexto),
        _ => (estado ?? "—", Tema.GrisSuave, Tema.GrisTexto)
    };

    public static string DescripcionEstadoVenta(string estado) => estado switch
    {
        "COMPLETADA" => "La venta se confirmó: el vehículo quedó VENDIDO y se generó la notificación.",
        "PENDIENTE" => "La venta fue aceptada pero aún no se confirma con el servicio de vehículos.",
        "EN_REVISION" => "La venta requiere revisión antes de confirmarse.",
        "FALLIDA" => "La venta no se concretó (por ejemplo, el vehículo ya no estaba disponible). No tiene precio.",
        _ => ""
    };
}
