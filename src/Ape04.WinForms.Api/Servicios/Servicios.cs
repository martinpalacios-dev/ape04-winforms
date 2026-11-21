using Ape04.WinForms.Api.Http;
using Ape04.WinForms.Api.Modelos;
using Ape04.WinForms.Api.Sesion;

namespace Ape04.WinForms.Api.Servicios;

/// <summary>Login por NGINX y lectura de identidad y rol.</summary>
public sealed class AuthService
{
    private readonly ApiClient _api;
    private readonly SesionUsuario _sesion;

    public AuthService(ApiClient api, SesionUsuario sesion)
    {
        _api = api;
        _sesion = sesion;
    }

    public async Task<Resultado<Identidad>> IniciarSesionAsync(string usuario, string contrasena, CancellationToken ct = default)
    {
        _sesion.Cerrar();
        var campos = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = usuario,
            ["password"] = contrasena
        };

        var token = await _api.PostFormSinTokenAsync<TokenRespuesta>("/oauth/token", campos, ct);
        if (!token.Exito)
            return Resultado<Identidad>.Falla(token.Error!);

        if (string.IsNullOrWhiteSpace(token.Valor!.AccessToken))
            return Resultado<Identidad>.Falla(LectorErrores.RespuestaInvalida(token.Status ?? 200, "POST", "/oauth/token", "La respuesta no contiene access_token"));

        _sesion.EstablecerToken(token.Valor.AccessToken, token.Valor.ExpiresIn);

        var identidad = await _api.GetAsync<Identidad>("/api/identidad", ct);
        if (!identidad.Exito)
        {
            _sesion.Cerrar();
            return identidad;
        }

        _sesion.EstablecerIdentidad(identidad.Valor!.Usuario, identidad.Valor.Roles);
        return identidad;
    }
}

/// <summary>Vehículos (API Java, balanceada por NGINX).</summary>
public sealed class VehiculosService
{
    private readonly ApiClient _api;
    public VehiculosService(ApiClient api) => _api = api;

    public Task<Resultado<List<Vehiculo>>> ListarAsync(string? marca, CancellationToken ct = default)
    {
        var ruta = string.IsNullOrWhiteSpace(marca)
            ? "/api/vehiculos"
            : "/api/vehiculos?marca=" + Uri.EscapeDataString(marca.Trim());
        return _api.GetAsync<List<Vehiculo>>(ruta, ct);
    }

    public Task<Resultado<Vehiculo>> CrearAsync(VehiculoNuevo nuevo, CancellationToken ct = default) =>
        _api.PostJsonAsync<Vehiculo>("/api/vehiculos", nuevo, ct);
}

/// <summary>Compradores (FastAPI).</summary>
public sealed class CompradoresService
{
    private readonly ApiClient _api;
    public CompradoresService(ApiClient api) => _api = api;

    public Task<Resultado<Pagina<Comprador>>> ListarAsync(int limit, int offset, CancellationToken ct = default) =>
        _api.GetAsync<Pagina<Comprador>>($"/api/compradores?limit={Math.Clamp(limit, 1, 100)}&offset={Math.Max(0, offset)}", ct);

    public Task<Resultado<Comprador>> CrearAsync(CompradorNuevo nuevo, CancellationToken ct = default) =>
        _api.PostJsonAsync<Comprador>("/api/compradores", nuevo, ct);
}

/// <summary>
/// Ventas (FastAPI): SOLO consulta. Windows Forms no registra ventas;
/// esa función es exclusiva de la PWA (y el backend la limita al rol OPERADOR).
/// </summary>
public sealed class VentasService
{
    private readonly ApiClient _api;
    public VentasService(ApiClient api) => _api = api;

    public Task<Resultado<Pagina<Venta>>> ListarAsync(string? estado, int limit, int offset, CancellationToken ct = default)
    {
        var ruta = $"/api/ventas?limit={Math.Clamp(limit, 1, 100)}&offset={Math.Max(0, offset)}";
        if (!string.IsNullOrWhiteSpace(estado)) ruta += "&estado=" + Uri.EscapeDataString(estado);
        return _api.GetAsync<Pagina<Venta>>(ruta, ct);
    }

    public Task<Resultado<Venta>> ObtenerAsync(int id, CancellationToken ct = default) =>
        _api.GetAsync<Venta>($"/api/ventas/{id}", ct);
}
