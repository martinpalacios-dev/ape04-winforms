using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ape04.WinForms.Api.Validacion;

/// <summary>
/// Reglas de formato de la interfaz. Son más estrictas que el backend a propósito
/// (placa AAA-9999, documento de 10 dígitos) y coinciden con los datos existentes.
/// El backend sigue siendo la autoridad: estas reglas solo evitan errores al escribir.
/// Cada método devuelve null si el valor es válido o un mensaje claro con la solución.
/// </summary>
public static partial class Reglas
{
    public const int LargoPlaca = 8;
    public const int LargoChasis = 17;
    public const int LargoDocumento = 10;
    public const int AnioMinimo = 1900;
    public static int AnioMaximo => DateTime.Now.Year + 1;
    public const decimal PrecioMaximo = 9_999_999.99m;

    [GeneratedRegex(@"^[A-Z]{3}-\d{4}$")] private static partial Regex RxPlaca();
    [GeneratedRegex(@"^[A-Z0-9]{17}$")] private static partial Regex RxChasis();
    [GeneratedRegex(@"^\d{10}$")] private static partial Regex RxDocumento();
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")] private static partial Regex RxCorreo();
    [GeneratedRegex(@"^[\p{L} ]+$")] private static partial Regex RxSoloLetras();
    [GeneratedRegex(@"^[\p{L}\p{N} .\-]+$")] private static partial Regex RxMarcaModelo();
    [GeneratedRegex(@"^\d{1,7}([.,]\d{1,2})?$")] private static partial Regex RxPrecio();

    public static string? Marca(string? v) => TextoLibre(v, "la marca", 2, 40);
    public static string? Modelo(string? v) => TextoLibre(v, "el modelo", 1, 40);

    public static string? Placa(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "Escriba la placa.";
        return RxPlaca().IsMatch(v) ? null : "Use el formato AAA-9999: tres letras, guion y cuatro números.";
    }

    public static string? Chasis(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el número de chasis.";
        if (v.Length != LargoChasis) return $"El chasis debe tener exactamente 17 caracteres (lleva {v.Length}).";
        return RxChasis().IsMatch(v) ? null : "Use solo letras y números, sin espacios.";
    }

    public static string? Anio(string? v, out int anio)
    {
        anio = 0;
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el año del vehículo.";
        if (!int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out anio))
            return "Escriba el año con cuatro números.";
        return anio < AnioMinimo || anio > AnioMaximo
            ? $"El año debe estar entre {AnioMinimo} y {AnioMaximo}."
            : null;
    }

    public static string? Color(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el color.";
        var t = v.Trim();
        if (t.Length < 3) return "El color debe tener al menos 3 letras.";
        if (t.Length > 30) return "El color admite como máximo 30 caracteres.";
        return RxSoloLetras().IsMatch(t) ? null : "El color solo admite letras y espacios.";
    }

    /// <summary>Acepta punto o coma como separador decimal; máximo 2 decimales y mayor que 0.</summary>
    public static string? Precio(string? v, out decimal precio)
    {
        precio = 0;
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el precio.";
        var t = v.Trim();
        if (!RxPrecio().IsMatch(t)) return "Use solo números y hasta 2 decimales (por ejemplo 15000.50).";
        precio = decimal.Parse(t.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        if (precio <= 0) return "El precio debe ser mayor que 0.";
        return precio > PrecioMaximo ? "El precio supera el máximo permitido." : null;
    }

    public static string? Documento(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el documento.";
        return RxDocumento().IsMatch(v) ? null : $"El documento debe tener 10 números (lleva {v.Length}).";
    }

    public static string? Nombre(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el nombre del comprador.";
        var t = v.Trim();
        if (t.Length < 3) return "El nombre debe tener al menos 3 letras.";
        if (t.Length > 100) return "El nombre admite como máximo 100 caracteres.";
        return RxSoloLetras().IsMatch(t) ? null : "El nombre solo admite letras y espacios.";
    }

    public static string? Correo(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return "Escriba el correo.";
        var t = v.Trim();
        if (t.Length > 120) return "El correo admite como máximo 120 caracteres.";
        return RxCorreo().IsMatch(t) ? null : "Escriba un correo válido, por ejemplo nombre@dominio.com.";
    }

    private static string? TextoLibre(string? v, string nombre, int min, int max)
    {
        if (string.IsNullOrWhiteSpace(v)) return $"Escriba {nombre}.";
        var t = v.Trim();
        if (t.Length < min) return $"{Capitalizar(nombre)} debe tener al menos {min} caracteres.";
        if (t.Length > max) return $"{Capitalizar(nombre)} admite como máximo {max} caracteres.";
        return RxMarcaModelo().IsMatch(t) ? null : $"{Capitalizar(nombre)} solo admite letras, números, espacios, punto y guion.";
    }

    private static string Capitalizar(string s) => char.ToUpper(s[0], CultureInfo.CurrentCulture) + s[1..];

    // ----- Depuradores: se aplican al escribir y al pegar texto -----

    /// <summary>Normaliza a AAA-9999: tres letras, guion automático y cuatro números.</summary>
    public static string NormalizarPlaca(string? texto)
    {
        var letras = new StringBuilder();
        var numeros = new StringBuilder();
        foreach (var c in (texto ?? "").ToUpperInvariant())
        {
            if (letras.Length < 3)
            {
                if (c is >= 'A' and <= 'Z') letras.Append(c);
            }
            else if (numeros.Length < 4 && char.IsAsciiDigit(c))
            {
                numeros.Append(c);
            }
        }
        return numeros.Length > 0 ? $"{letras}-{numeros}" : letras.ToString();
    }

    public static string NormalizarChasis(string? texto) =>
        Filtrar(texto?.ToUpperInvariant(), c => c is >= 'A' and <= 'Z' || char.IsAsciiDigit(c), LargoChasis);

    public static string NormalizarDigitos(string? texto, int maximo) =>
        Filtrar(texto, char.IsAsciiDigit, maximo);

    public static string NormalizarLetras(string? texto, int maximo) =>
        ColapsarEspacios(Filtrar(texto, c => char.IsLetter(c) || c == ' ', maximo));

    public static string NormalizarMarcaModelo(string? texto, int maximo) =>
        ColapsarEspacios(Filtrar(texto, c => char.IsLetterOrDigit(c) || c is ' ' or '.' or '-', maximo));

    public static string NormalizarCorreo(string? texto) =>
        Filtrar(texto, c => !char.IsWhiteSpace(c) && !char.IsControl(c), 120);

    /// <summary>Solo números y un separador decimal, con máximo 2 decimales.</summary>
    public static string NormalizarPrecio(string? texto)
    {
        var sb = new StringBuilder();
        var separador = false;
        var decimales = 0;
        var enteros = 0;
        foreach (var c in texto ?? "")
        {
            if (char.IsAsciiDigit(c))
            {
                if (separador)
                {
                    if (decimales == 2) continue;
                    decimales++;
                }
                else
                {
                    if (enteros == 7) continue;
                    enteros++;
                }
                sb.Append(c);
            }
            else if ((c == '.' || c == ',') && !separador && sb.Length > 0)
            {
                separador = true;
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static string Filtrar(string? texto, Func<char, bool> permitido, int maximo)
    {
        var sb = new StringBuilder();
        foreach (var c in texto ?? "")
        {
            if (sb.Length >= maximo) break;
            if (permitido(c)) sb.Append(c);
        }
        return sb.ToString();
    }

    private static string ColapsarEspacios(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c == ' ' && (sb.Length == 0 || sb[^1] == ' ')) continue;
            sb.Append(c);
        }
        return sb.ToString();
    }
}
