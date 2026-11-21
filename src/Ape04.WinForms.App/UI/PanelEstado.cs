using Ape04.WinForms.Api.Http;

namespace Ape04.WinForms.App.UI;

/// <summary>
/// Estados explícitos y distintos de una lista: cargando, vacío, error y sin conexión.
/// Se superpone a la tabla. El error ofrece "Reintentar" y "Detalles técnicos".
/// </summary>
public sealed class PanelEstado : UserControl
{
    private readonly Label _icono;
    private readonly Label _titulo;
    private readonly Label _mensaje;
    private readonly ProgressBar _progreso;
    private readonly Button _accion;
    private readonly LinkLabel _verDetalle;
    private readonly TextBox _detalle;
    private Action? _alAccion;

    public PanelEstado()
    {
        Dock = DockStyle.Fill;
        BackColor = Tema.Superficie;
        Visible = false;

        _icono = new Label { AutoSize = true, Font = Tema.Icono, ForeColor = Tema.TextoSecundario, Anchor = AnchorStyles.None, Margin = new Padding(0, 0, 0, 6) };
        _titulo = new Label { AutoSize = true, Font = Tema.Subtitulo, ForeColor = Tema.Texto, Anchor = AnchorStyles.None };
        _mensaje = new Label { AutoSize = true, Font = Tema.Normal, ForeColor = Tema.TextoSecundario, Anchor = AnchorStyles.None, TextAlign = ContentAlignment.MiddleCenter, MaximumSize = new Size(460, 0), Margin = new Padding(0, 6, 0, 12) };
        _progreso = new ProgressBar { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 25, Width = 220, Height = 6, Anchor = AnchorStyles.None, Visible = false };
        _accion = Tema.BotonPrimario("Reintentar");
        _accion.Anchor = AnchorStyles.None;
        _accion.Click += (_, _) => _alAccion?.Invoke();
        _detalle = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            Font = Tema.Monoespaciada,
            Width = 420,
            Height = 110,
            Anchor = AnchorStyles.None,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Tema.GrisSuave,
            Visible = false,
            AccessibleName = "Detalles técnicos"
        };
        _verDetalle = new LinkLabel { Text = "Ver detalles técnicos", AutoSize = true, Anchor = AnchorStyles.None, Font = Tema.Pequena, Margin = new Padding(0, 10, 0, 0) };
        _verDetalle.LinkClicked += (_, _) =>
        {
            _detalle.Visible = !_detalle.Visible;
            _verDetalle.Text = _detalle.Visible ? "Ocultar detalles técnicos" : "Ver detalles técnicos";
        };

        var centro = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 9, BackColor = Tema.Superficie };
        centro.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        centro.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        for (var i = 0; i < 7; i++) centro.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        centro.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        centro.Controls.Add(_icono, 0, 1);
        centro.Controls.Add(_titulo, 0, 2);
        centro.Controls.Add(_mensaje, 0, 3);
        centro.Controls.Add(_progreso, 0, 4);
        centro.Controls.Add(_accion, 0, 5);
        centro.Controls.Add(_verDetalle, 0, 6);
        centro.Controls.Add(_detalle, 0, 7);
        Controls.Add(centro);
    }

    public void MostrarCargando(string texto)
    {
        Configurar("⏳", texto, "Consultando el servidor…", Tema.TextoSecundario, null, null, null);
        _progreso.Visible = true;
    }

    public void MostrarVacio(string titulo, string mensaje, string? textoAccion = null, Action? accion = null) =>
        Configurar("☐", titulo, mensaje, Tema.TextoSecundario, textoAccion, accion, null);

    public void MostrarError(ErrorApi error, Action reintentar)
    {
        var icono = error.Tipo == TipoError.SinConexion ? "⚡" : "⚠";
        var color = error.Tipo == TipoError.SinConexion ? Tema.AdvertenciaTexto : Tema.ErrorTexto;
        Configurar(icono, error.TituloAmigable, error.Mensaje, color,
            error.Tipo is TipoError.NoAutenticado or TipoError.SinPermiso ? null : "Reintentar",
            reintentar, error.DetalleTecnico());
    }

    public void Ocultar() => Visible = false;

    private void Configurar(string icono, string titulo, string mensaje, Color colorIcono, string? textoAccion, Action? accion, string? detalle)
    {
        SuspendLayout();
        _icono.Text = icono;
        _icono.ForeColor = colorIcono;
        _titulo.Text = titulo;
        _mensaje.Text = mensaje;
        _progreso.Visible = false;
        _alAccion = accion;
        _accion.Visible = textoAccion is not null && accion is not null;
        _accion.Text = textoAccion ?? "";
        _verDetalle.Visible = detalle is not null;
        _verDetalle.Text = "Ver detalles técnicos";
        _detalle.Visible = false;
        _detalle.Text = detalle ?? "";
        AccessibleName = $"{titulo}. {mensaje}";
        Visible = true;
        BringToFront();
        ResumeLayout(true);
    }
}
