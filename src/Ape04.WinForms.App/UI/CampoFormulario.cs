namespace Ape04.WinForms.App.UI;

/// <summary>
/// Campo con etiqueta visible, caja de texto, ayuda bajo el campo y error en
/// línea (reconocimiento antes que recuerdo). El borde cambia al enfocar
/// (foco visible) y al haber error, y el error lleva ícono y texto, no solo color.
/// El ancho lo decide el contenedor; la altura se calcula según el texto de ayuda.
/// </summary>
public sealed class CampoFormulario : UserControl
{
    private const int AltoCaja = 38;

    private readonly Label _titulo;
    private readonly Panel _borde;
    private readonly Panel _interior;
    private readonly Label _mensaje;
    private readonly string _ayuda;
    private string? _error;

    public TextBox Caja { get; }
    public string Nombre { get; }

    public string Texto
    {
        get => Caja.Text.Trim();
        set => Caja.Text = value;
    }

    public bool TieneError => _error is not null;

    public CampoFormulario(string nombre, string titulo, string ayuda, int maximo, bool obligatorio = true)
    {
        Nombre = nombre;
        _ayuda = ayuda;
        BackColor = Tema.Superficie;
        Margin = new Padding(0, 0, 0, 10);
        Width = 320;

        _titulo = Tema.Etiquetar(obligatorio ? titulo + " *" : titulo, Tema.Etiqueta, Tema.Texto);

        Caja = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = Tema.Normal,
            ForeColor = Tema.Texto,
            BackColor = Tema.Superficie,
            MaxLength = maximo,
            AccessibleName = titulo,
            AccessibleDescription = ayuda
        };

        _interior = new Panel { BackColor = Tema.Superficie };
        _interior.Controls.Add(Caja);
        _interior.Click += (_, _) => Caja.Focus();

        _borde = new Panel { BackColor = Tema.BordeFuerte };
        _borde.Controls.Add(_interior);
        _borde.Click += (_, _) => Caja.Focus();

        _mensaje = new Label { AutoSize = true, Font = Tema.Pequena, ForeColor = Tema.TextoSecundario, Text = ayuda };

        Controls.Add(_titulo);
        Controls.Add(_borde);
        Controls.Add(_mensaje);

        Caja.Enter += (_, _) => PintarBorde();
        Caja.Leave += (_, _) => PintarBorde();
        Caja.TextChanged += (_, _) => { if (_error is not null) MostrarError(null); };
        _titulo.Click += (_, _) => Caja.Focus();
        _mensaje.TextChanged += (_, _) => Distribuir();
        Resize += (_, _) => Distribuir();
        Distribuir();
    }

    /// <summary>Ubica las piezas a todo el ancho disponible y ajusta la altura.</summary>
    private void Distribuir()
    {
        var ancho = Math.Max(120, ClientSize.Width);
        _titulo.Location = new Point(0, 0);

        var altoCaja = Math.Max(AltoCaja, Caja.PreferredHeight + 16);
        _borde.SetBounds(0, _titulo.Bottom + 4, ancho, altoCaja);
        _interior.SetBounds(1, 1, ancho - 2, altoCaja - 2);
        Caja.SetBounds(10, (altoCaja - 2 - Caja.PreferredHeight) / 2, ancho - 22, Caja.PreferredHeight);

        _mensaje.MaximumSize = new Size(ancho, 0);
        _mensaje.Location = new Point(0, _borde.Bottom + 4);

        var alto = _mensaje.Bottom;
        if (Height != alto) Height = alto;
    }

    /// <summary>Aplica fuentes más grandes o más pequeñas según el tamaño de la ventana.</summary>
    public void Escalar(Font titulo, Font caja, Font mensaje)
    {
        _titulo.Font = titulo;
        Caja.Font = caja;
        _mensaje.Font = mensaje;
        Distribuir();
    }

    public void MostrarError(string? error)
    {
        _error = error;
        if (error is null)
        {
            _mensaje.Text = _ayuda;
            _mensaje.ForeColor = Tema.TextoSecundario;
            Caja.AccessibleDescription = _ayuda;
        }
        else
        {
            _mensaje.Text = "⚠ " + error;
            _mensaje.ForeColor = Tema.ErrorTexto;
            Caja.AccessibleDescription = "Error: " + error;
        }
        PintarBorde();
    }

    public void Habilitar(bool habilitado)
    {
        Caja.ReadOnly = !habilitado;
        Caja.TabStop = habilitado;
        Caja.BackColor = habilitado ? Tema.Superficie : Tema.GrisSuave;
        _interior.BackColor = Caja.BackColor;
    }

    private void PintarBorde() =>
        _borde.BackColor = _error is not null ? Tema.Error
            : Caja.Focused ? Tema.Acento
            : Tema.BordeFuerte;
}
