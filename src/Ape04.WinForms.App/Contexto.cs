using Ape04.WinForms.Api.Configuracion;
using Ape04.WinForms.Api.Http;
using Ape04.WinForms.Api.Servicios;
using Ape04.WinForms.Api.Sesion;

namespace Ape04.WinForms.App;

/// <summary>Agrupa los servicios compartidos por los formularios (sin estado de interfaz).</summary>
public sealed class Contexto
{
    public ApiConfig Config { get; }
    public ApiClient Api { get; }
    public SesionUsuario Sesion { get; }
    public AuthService Auth { get; }
    public VehiculosService Vehiculos { get; }
    public CompradoresService Compradores { get; }
    public VentasService Ventas { get; }

    public Contexto(ApiConfig config, ApiClient api, SesionUsuario sesion)
    {
        Config = config;
        Api = api;
        Sesion = sesion;
        Auth = new AuthService(api, sesion);
        Vehiculos = new VehiculosService(api);
        Compradores = new CompradoresService(api);
        Ventas = new VentasService(api);
    }
}
