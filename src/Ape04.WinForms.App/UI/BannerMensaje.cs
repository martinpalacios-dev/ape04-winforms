using Ape04.WinForms.Api.Http;

namespace Ape04.WinForms.App.UI;

/// <summary>
/// Aviso en línea (éxito, error, advertencia o información) con ícono, texto y,
/// en los errores, un "Detalles técnicos" plegable con el código HTTP y el codigo
/// del servidor (evidencia para el informe). El ancho lo decide el contenedor y
/// la altura se ajusta exactamente al contenido.
/// </summary>
public sealed class BannerMensaje : UserControl
{
    private const int AnchoFranja = 4;
    private const int AnchoIcono = 28;
    private const int AnchoCerrar = 34;

    private readonly Panel _franja;
    private readonly Label _icono;
    private readonly Label _texto;
    private readonly LinkLabel _verDetalle;
    private readonly TextBox _detalle;
    private readonly Button _cerrar;
    private readonly Button _accion;
    private Action? _alAccion;

    public BannerMensaje()
    {
        Visible = false;
        Dock = DockStyle.Top;
        Margin = new Padding(0, 0, 0, 12);
        AccessibleRole = AccessibleRole.Alert;
        Height = 44;

        _franja = new Panel();
        _icono = new Label { AutoSize = false, Font = new Font("Segoe UI Symbol", 11f), TextAlign = ContentAlignment.TopCenter };
        _texto = new Label { AutoSize = true, Font = Tema.Normal };
        _verDetalle = new LinkLabel { Text = "Ver detalles técnicos", AutoSize = true, Font = Tema.Pequena, Visible = false };
        _verDetalle.LinkClicked += (_, _) => AlternarDetalle();
        _detalle = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            Font = Tema.Monoespaciada,
            Visible = false,
            Height = 96,
            ScrollBars = ScrollBars.Vertical,
            AccessibleName = "Detalles técnicos"
        };
        _accion = Tema.BotonSecundario("Reintentar");
        _accion.Visible = false;
        _accion.Click += (_, _) => _alAccion?.Invoke();
        _cerrar = new Button
        {
            Text = "✕",
            FlatStyle = FlatStyle.Flat,
            Font = Tema.Normal,
            Cursor = Cursors.Hand,
            AccessibleName = "Cerrar aviso",
            Size = new Size(AnchoCerrar, 32)
        };
        _cerrar.FlatAppearance.BorderSize = 0;
        _cerrar.Click += (_, _) => Ocultar();

        Controls.AddRange(new Control[] { _franja, _icono, _texto, _verDetalle, _detalle, _accion, _cerrar });
        Resize += (_, _) => Distribuir();
    }

    /// <summary>Ubica las piezas y calcula el alto exacto (sin espacio sobrante).</summary>
    private void Distribuir()
    {
        const int pad = 10;
        var derecha = _cerrar.Visible ? AnchoCerrar + 4 : pad;
        var x = AnchoFranja + 8 + AnchoIcono;
        var ancho = Math.Max(80, Width - x - derecha);

        _texto.MaximumSize = new Size(ancho, 0);
        _texto.Location = new Point(x, pad);
        var y = _texto.Bottom + 4;

        if (_verDetalle.Visible)
        {
            _verDetalle.Location = new Point(x, y);
            y = _verDetalle.Bottom + 4;
        }
        if (_detalle.Visible)
        {
            _detalle.SetBounds(x, y, ancho, _detalle.Height);
            y = _detalle.Bottom + 6;
        }
        if (_accion.Visible)
        {
            _accion.Location = new Point(x, y + 2);
            y = _accion.Bottom + 4;
        }

        var alto = Math.Max(y + pad - 4, 40);
        _franja.SetBounds(0, 0, AnchoFranja, alto);
        _icono.SetBounds(AnchoFranja + 6, pad - 1, AnchoIcono, 24);
        _cerrar.Location = new Point(Width - AnchoCerrar - 2, 4);
        if (Height != alto) Height = alto;
    }

    public void Exito(string texto) => Mostrar("✓", texto, Tema.ExitoSuave, Tema.ExitoTexto, Tema.Exito, null);
    public void Advertencia(string texto) => Mostrar("⚠", texto, Tema.AdvertenciaSuave, Tema.AdvertenciaTexto, Tema.Advertencia, null);

    public void Informacion(string texto, bool cerrable = true)
    {
        Mostrar("ℹ", texto, Tema.InfoSuave, Tema.InfoTexto, Tema.Informacion, null);
        _cerrar.Visible = cerrable;
        Distribuir();
    }

    public void Error(ErrorApi error, Action? reintentar = null)
    {
        Mostrar("✕", $"{error.TituloAmigable}: {error.Mensaje}", Tema.ErrorSuave, Tema.ErrorTexto, Tema.Error, error.DetalleTecnico());
        _alAccion = reintentar;
        _accion.Visible = reintentar is not null && error.EsRecuperable;
        Distribuir();
    }

    public void ErrorTexto(string texto) => Mostrar("✕", texto, Tema.ErrorSuave, Tema.ErrorTexto, Tema.Error, null);

    public void Ocultar() => Visible = false;

    private void Mostrar(string icono, string texto, Color fondo, Color frente, Color franja, string? detalle)
    {
        SuspendLayout();
        BackColor = fondo;
        _franja.BackColor = franja;
        _icono.Text = icono;
        _icono.ForeColor = frente;
        _texto.Text = texto;
        _texto.ForeColor = frente;
        _cerrar.BackColor = fondo;
        _cerrar.ForeColor = frente;
        _cerrar.FlatAppearance.MouseOverBackColor = ControlPaint.Dark(fondo, 0.05f);
        _cerrar.Visible = true;
        _accion.Visible = false;
        _alAccion = null;
        _detalle.Text = detalle ?? "";
        _detalle.BackColor = fondo;
        _detalle.ForeColor = frente;
        _detalle.Visible = false;
        _verDetalle.Visible = detalle is not null;
        _verDetalle.Text = "Ver detalles técnicos";
        _verDetalle.LinkColor = frente;
        _verDetalle.ActiveLinkColor = frente;
        AccessibleName = texto;
        Visible = true;
        ResumeLayout(false);
        Distribuir();
    }

    private void AlternarDetalle()
    {
        _detalle.Visible = !_detalle.Visible;
        _verDetalle.Text = _detalle.Visible ? "Ocultar detalles técnicos" : "Ver detalles técnicos";
        Distribuir();
    }
}
