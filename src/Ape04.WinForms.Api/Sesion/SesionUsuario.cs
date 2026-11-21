namespace Ape04.WinForms.Api.Sesion;

/// <summary>
/// Sesión en memoria. El token nunca se escribe en disco, registro ni pantalla.
/// No existe refresh: al vencer, se vuelve a iniciar sesión.
/// </summary>
public sealed class SesionUsuario
{
    private string? _token;

    public string? Usuario { get; private set; }
    public IReadOnlyList<string> Roles { get; private set; } = Array.Empty<string>();
    public DateTime? ExpiraUtc { get; private set; }

    public bool Activa => _token is not null && (ExpiraUtc is null || DateTime.UtcNow < ExpiraUtc);

    public string RolPrincipal =>
        Roles.Select(r => r.StartsWith("ROLE_", StringComparison.OrdinalIgnoreCase) ? r[5..] : r)
             .OrderBy(r => r switch { "ADMIN" => 0, "OPERADOR" => 1, "CONSULTA" => 2, _ => 3 })
             .FirstOrDefault() ?? "SIN ROL";

    public bool TieneRol(string rol) =>
        Roles.Any(r => r.Equals("ROLE_" + rol, StringComparison.OrdinalIgnoreCase) ||
                       r.Equals(rol, StringComparison.OrdinalIgnoreCase));

    /// <summary>POST de vehículos y compradores: OPERADOR o ADMIN (el backend decide en última instancia).</summary>
    public bool PuedeRegistrar => TieneRol("ADMIN") || TieneRol("OPERADOR");

    public TimeSpan TiempoRestante =>
        ExpiraUtc is null ? TimeSpan.Zero : (ExpiraUtc.Value - DateTime.UtcNow) is var t && t > TimeSpan.Zero ? t : TimeSpan.Zero;

    internal string? Token => Activa ? _token : null;

    internal void EstablecerToken(string token, int expiraEnSegundos)
    {
        _token = token;
        ExpiraUtc = DateTime.UtcNow.AddSeconds(expiraEnSegundos > 0 ? expiraEnSegundos : 1800);
    }

    internal void EstablecerIdentidad(string usuario, IEnumerable<string> roles)
    {
        Usuario = usuario;
        Roles = roles.ToArray();
    }

    public void Cerrar()
    {
        _token = null;
        Usuario = null;
        Roles = Array.Empty<string>();
        ExpiraUtc = null;
    }
}
