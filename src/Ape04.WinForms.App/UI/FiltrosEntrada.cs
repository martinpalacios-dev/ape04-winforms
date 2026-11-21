namespace Ape04.WinForms.App.UI;

/// <summary>
/// Prevención de errores al escribir: bloquea las teclas no válidas y depura
/// también el texto pegado (Ctrl+V, clic derecho → Pegar o arrastrar).
/// </summary>
public static class FiltrosEntrada
{
    public static void Aplicar(TextBox caja, Func<string, string> normalizar, Func<char, bool>? teclaPermitida = null)
    {
        if (teclaPermitida is not null)
        {
            caja.KeyPress += (_, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !teclaPermitida(e.KeyChar))
                    e.Handled = true;
            };
        }

        var aplicando = false;
        caja.TextChanged += (_, _) =>
        {
            if (aplicando) return;
            var original = caja.Text;
            var limpio = normalizar(original);
            if (limpio == original) return;

            aplicando = true;
            var cursor = caja.SelectionStart;
            caja.Text = limpio;
            caja.SelectionStart = Math.Clamp(cursor + (limpio.Length - original.Length), 0, limpio.Length);
            aplicando = false;
        };
    }

    public static bool EsLetra(char c) => char.IsLetter(c) || c == ' ';
    public static bool EsDigito(char c) => char.IsAsciiDigit(c);
    public static bool EsAlfanumerico(char c) => char.IsAsciiLetter(c) || char.IsAsciiDigit(c);
    public static bool EsPlaca(char c) => char.IsAsciiLetter(c) || char.IsAsciiDigit(c) || c == '-';
    public static bool EsPrecio(char c) => char.IsAsciiDigit(c) || c == '.' || c == ',';
    public static bool EsMarcaModelo(char c) => char.IsLetterOrDigit(c) || c is ' ' or '.' or '-';
    public static bool EsCorreo(char c) => !char.IsWhiteSpace(c);
}
