namespace Ape04.WinForms.Api.Http;

/// <summary>Resultado tipado de una llamada: éxito con valor o error interpretado.</summary>
public sealed class Resultado<T>
{
    public bool Exito { get; private init; }
    public T? Valor { get; private init; }
    public ErrorApi? Error { get; private init; }
    public int? Status { get; private init; }
    public string? Location { get; private init; }

    public bool FueCancelado => Error?.Tipo == TipoError.Cancelado;

    public static Resultado<T> Ok(T valor, int status, string? location = null) =>
        new() { Exito = true, Valor = valor, Status = status, Location = location };

    public static Resultado<T> Falla(ErrorApi error) =>
        new() { Exito = false, Error = error, Status = error.Status };
}
