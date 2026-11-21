using System.Text.Json.Serialization;

namespace Ape04.WinForms.Api.Modelos;

// Nombres tomados de las muestras reales obtenidas contra NGINX (JSON en camelCase).

/// <summary>Respuesta de POST /oauth/token.</summary>
public sealed class TokenRespuesta
{
    [JsonPropertyName("access_token")] public string? AccessToken { get; set; }
    [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
    [JsonPropertyName("token_type")] public string? TokenType { get; set; }
    [JsonPropertyName("scope")] public string? Scope { get; set; }
    // refresh_token se ignora a propósito: el servidor no ofrece refresh.
}

/// <summary>GET /api/identidad → {"usuario":"usuario_admin","roles":["ROLE_ADMIN"]}</summary>
public sealed class Identidad
{
    public string Usuario { get; set; } = "";
    public List<string> Roles { get; set; } = new();
}

/// <summary>VehiculoResponse de la API Java.</summary>
public sealed class Vehiculo
{
    public int IdVehiculo { get; set; }
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public string Placa { get; set; } = "";
    public string Chasis { get; set; } = "";
    public int Anio { get; set; }
    public string Color { get; set; } = "";
    public decimal Precio { get; set; }
    public string Estado { get; set; } = "";
}

/// <summary>Cuerpo de POST /api/vehiculos (sin idVehiculo ni estado).</summary>
public sealed class VehiculoNuevo
{
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public string Placa { get; set; } = "";
    public string Chasis { get; set; } = "";
    public int Anio { get; set; }
    public string Color { get; set; } = "";
    public decimal Precio { get; set; }
}

/// <summary>Comprador. POST devuelve {id, nombre, correo}; el listado añade documento.</summary>
public sealed class Comprador
{
    public int Id { get; set; }
    public string? Documento { get; set; }
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
}

/// <summary>Cuerpo de POST /api/compradores.</summary>
public sealed class CompradorNuevo
{
    public string Documento { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
}

/// <summary>Venta de FastAPI. precioAcordado llega como cadena o null.</summary>
public sealed class Venta
{
    public int Id { get; set; }
    public string? OperacionId { get; set; }
    public int VehiculoId { get; set; }
    public int CompradorId { get; set; }
    public string? PrecioAcordado { get; set; }
    public string? Moneda { get; set; }
    public string Estado { get; set; } = "";
    public string Notificacion { get; set; } = "";
    [JsonPropertyName("fechaUTC")] public string? FechaUtc { get; set; }
}

/// <summary>Listados paginados de FastAPI: {total, limit, offset, items}.</summary>
public sealed class Pagina<T>
{
    public int Total { get; set; }
    public int Limit { get; set; }
    public int Offset { get; set; }
    public List<T> Items { get; set; } = new();
}
