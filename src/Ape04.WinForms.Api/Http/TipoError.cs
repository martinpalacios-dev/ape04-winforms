namespace Ape04.WinForms.Api.Http;

/// <summary>Clasificación de los fallos para decidir cómo los presenta la interfaz.</summary>
public enum TipoError
{
    NoAutenticado,
    SinPermiso,
    NoEncontrado,
    Conflicto,
    Validacion,
    ServicioNoDisponible,
    SinConexion,
    TiempoAgotado,
    Cancelado,
    Desconocido
}
