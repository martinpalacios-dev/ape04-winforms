using Ape04.WinForms.Api.Http;
using Ape04.WinForms.App.UI;
using Ape04.WinForms.App.Vistas;

namespace Ape04.WinForms.App.Formularios;

/// <summary>
/// Ventana principal: cabecera con usuario, rol y tiempo de sesión; menú lateral
/// con las secciones; barra de estado con la conexión y la última acción.
/// Las secciones se registran en archivos parciales (MainForm.Vehiculos.cs, etc.).
/// </summary>
public sealed partial class MainForm : Form
{
    private readonly Contexto _ctx;
    private readonly List<Seccion> _secciones = new();
    private readonly Dictionary<Seccion, VistaBase> _vistas = new();
    private readonly List<Button> _botonesMenu = new();
    private readonly Panel _contenido;
    private readonly Label _usuario;
    private readonly Label _sesion;
    private readonly Panel _avisoSesion;
    private readonly Label _textoAvisoSesion;
    private readonly ToolStripStatusLabel _estadoConexion;
    private readonly ToolStripStatusLabel _estadoAccion;
    private readonly System.Windows.Forms.Timer _reloj;
    private Seccion? _actual;
    private bool _reautenticando;
    private bool _avisoMostrado;
    private bool _cerrandoPorSesion;
    private readonly Panel _menu;
    private readonly Label _tituloMenu;
    private readonly Label _notaMenu;
    private readonly FlowLayoutPanel _izquierdaCabecera;
    private bool? _menuCompacto;

    /// <summary>true si la ventana se cerró para volver a la pantalla de inicio de sesión.</summary>
    public bool SolicitoCerrarSesion { get; private set; }

    // Cada sección se implementa en su propio archivo parcial; si el archivo
    // no existe, el compilador elimina la llamada y la app sigue compilando.
    partial void RegistrarVehiculos();
    partial void RegistrarCompradores();
    partial void RegistrarVentas();

    public MainForm(Contexto ctx)
    {
        _ctx = ctx;
        Text = "AutoGestión · Administración";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 560);
        Size = new Size(1360, 840);
        BackColor = Tema.Fondo;
        Font = Tema.Normal;
        KeyPreview = true;

        RegistrarVehiculos();
        RegistrarCompradores();
        RegistrarVentas();

        // ----- Cabecera -----
        var cabecera = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Tema.Primario, Padding = new Padding(24, 0, 16, 0) };
        var marca = Tema.Etiquetar("🚗  AutoGestión", Tema.Subtitulo, Color.White);
        var modulo = Tema.Etiquetar("Administración", Tema.Normal, ColorTranslator.FromHtml("#C7D2FE"));
        _izquierdaCabecera = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, BackColor = Tema.Primario, Padding = new Padding(0, 20, 0, 0), WrapContents = false };
        modulo.Margin = new Padding(8, 3, 0, 0);
        _izquierdaCabecera.Controls.Add(marca);
        _izquierdaCabecera.Controls.Add(modulo);

        _usuario = Tema.Etiquetar("", Tema.Negrita, Color.White);
        _usuario.Margin = new Padding(0, 22, 16, 0);
        _sesion = Tema.Etiquetar("", Tema.Normal, ColorTranslator.FromHtml("#C7D2FE"));
        _sesion.Margin = new Padding(0, 22, 16, 0);
        _sesion.AccessibleName = "Tiempo restante de la sesión";
        var ayuda = Tema.BotonEnCabecera("?  Ayuda");
        ayuda.Margin = new Padding(0, 12, 8, 0);
        ayuda.Click += (_, _) => MostrarAyuda();
        var salir = Tema.BotonEnCabecera("Cerrar sesión");
        salir.Margin = new Padding(0, 12, 0, 0);
        salir.Click += (_, _) => CerrarSesion();
        var derecha = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, BackColor = Tema.Primario, WrapContents = false };
        derecha.Controls.AddRange(new Control[] { _usuario, _sesion, ayuda, salir });
        cabecera.Controls.Add(derecha);
        cabecera.Controls.Add(_izquierdaCabecera);

        // ----- Aviso de sesión por vencer -----
        _avisoSesion = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Tema.AdvertenciaSuave, Visible = false, Padding = new Padding(24, 0, 0, 0) };
        _textoAvisoSesion = Tema.Etiquetar("", Tema.Negrita, Tema.AdvertenciaTexto);
        _textoAvisoSesion.Dock = DockStyle.Fill;
        _textoAvisoSesion.AutoSize = false;
        _textoAvisoSesion.TextAlign = ContentAlignment.MiddleLeft;
        _avisoSesion.Controls.Add(_textoAvisoSesion);

        // ----- Menú lateral -----
        _menu = new Panel { Dock = DockStyle.Left, Width = 232, BackColor = Tema.Superficie, Padding = new Padding(12, 20, 12, 12) };
        var lineaMenu = new Panel { Dock = DockStyle.Left, Width = 1, BackColor = Tema.Borde };
        var pilaMenu = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Tema.Superficie };
        _tituloMenu = Tema.Etiquetar("SECCIONES", Tema.Etiqueta, Tema.TextoSecundario);
        _tituloMenu.Margin = new Padding(8, 0, 0, 8);
        pilaMenu.Controls.Add(_tituloMenu);
        for (var i = 0; i < _secciones.Count; i++)
        {
            var s = _secciones[i];
            var b = CrearBotonMenu(s, i + 1);
            _botonesMenu.Add(b);
            pilaMenu.Controls.Add(b);
        }
        _notaMenu = Tema.Etiquetar("Atajos: Ctrl+1…3 secciones · F5 actualizar · F1 ayuda", Tema.Pequena, Tema.TextoSecundario);
        _notaMenu.MaximumSize = new Size(200, 0);
        _notaMenu.Margin = new Padding(8, 24, 0, 0);
        pilaMenu.Controls.Add(_notaMenu);
        _menu.Controls.Add(pilaMenu);

        // ----- Contenido -----
        _contenido = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fondo, Padding = new Padding(28, 24, 28, 16) };
        if (_secciones.Count == 0)
        {
            var vacio = Tema.Etiquetar("Aún no hay secciones disponibles en esta versión.", Tema.Subtitulo, Tema.TextoSecundario);
            vacio.Location = new Point(28, 24);
            _contenido.Controls.Add(vacio);
        }

        // ----- Barra de estado -----
        var barra = new StatusStrip { BackColor = Tema.Superficie, SizingGrip = false, Font = Tema.Pequena };
        _estadoConexion = new ToolStripStatusLabel($"● Servidor: {_ctx.Config.BaseUrl}") { ForeColor = Tema.ExitoTexto };
        _estadoAccion = new ToolStripStatusLabel("Listo") { Spring = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.TextoSecundario };
        var version = new ToolStripStatusLabel("Windows Forms · .NET 8") { ForeColor = Tema.TextoSecundario };
        barra.Items.AddRange(new ToolStripItem[] { _estadoConexion, new ToolStripSeparator(), _estadoAccion, version });

        Controls.Add(_contenido);
        Controls.Add(lineaMenu);
        Controls.Add(_menu);
        Controls.Add(_avisoSesion);
        Controls.Add(cabecera);
        Controls.Add(barra);

        _reloj = new System.Windows.Forms.Timer { Interval = 1000 };
        _reloj.Tick += (_, _) => ActualizarSesion();

        _ctx.Api.SesionExpirada += AlExpirarSesion;
        Shown += async (_, _) =>
        {
            ActualizarIdentidad();
            _reloj.Start();
            if (_secciones.Count > 0) await MostrarSeccionAsync(_secciones[0]);
        };
        Resize += (_, _) => AdaptarMenu();
        Load += (_, _) => AdaptarMenu();
        FormClosing += AlCerrar;
        FormClosed += (_, _) =>
        {
            _reloj.Stop();
            _ctx.Api.SesionExpirada -= AlExpirarSesion;
        };
    }

    private static readonly Font FuenteIconoMenu = new("Segoe UI Emoji", 14f);

    private int S(int valor) => (int)Math.Round(valor * DeviceDpi / 96f);

    /// <summary>En ventanas angostas el menú lateral se contrae a íconos (con descripción emergente y nombre accesible).</summary>
    private void AdaptarMenu()
    {
        var compacto = ClientSize.Width < S(1080);
        if (_menuCompacto == compacto) return;
        _menuCompacto = compacto;

        SuspendLayout();
        _menu.Width = compacto ? S(76) : S(232);
        _menu.Padding = compacto ? new Padding(S(8), S(20), S(8), S(12)) : new Padding(S(12), S(20), S(12), S(12));
        _tituloMenu.Visible = !compacto;
        _notaMenu.Visible = !compacto;
        _izquierdaCabecera.Controls[1].Visible = !compacto; // texto "Administración"
        foreach (var b in _botonesMenu)
        {
            b.Width = compacto ? S(58) : S(206);
            b.TextAlign = compacto ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft;
            b.Padding = compacto ? new Padding(0) : new Padding(S(12), 0, 0, 0);
        }
        PintarMenu();
        ResumeLayout(true);
    }

    private void PintarMenu()
    {
        foreach (var b in _botonesMenu)
        {
            var s = (Seccion)b.Tag!;
            var activo = Equals(s, _actual);
            b.BackColor = activo ? Tema.AzulSuave : Tema.Superficie;
            b.ForeColor = activo ? Tema.AzulTexto : Tema.Texto;
            b.FlatAppearance.MouseOverBackColor = activo ? Tema.AzulSuave : Tema.GrisSuave;
            b.Font = _menuCompacto == true ? FuenteIconoMenu : Tema.Negrita;
            b.Text = _menuCompacto == true
                ? s.Icono
                : (activo ? "▍" : "") + $"{s.Icono}   {s.Titulo}";
        }
    }

    private Button CrearBotonMenu(Seccion s, int numero)
    {
        var b = new Button
        {
            Text = $"{s.Icono}   {s.Titulo}",
            Width = 206,
            Height = 48,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Font = Tema.Negrita,
            ForeColor = Tema.Texto,
            BackColor = Tema.Superficie,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 0, 4),
            AccessibleName = $"{s.Titulo} (Ctrl+{numero})",
            Tag = s
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Tema.GrisSuave;
        new ToolTip().SetToolTip(b, $"{s.Ayuda}  ·  Ctrl+{numero}");
        b.Click += async (_, _) => await MostrarSeccionAsync(s);
        return b;
    }

    private async Task MostrarSeccionAsync(Seccion s)
    {
        if (_actual == s) return;
        _actual = s;

        PintarMenu();

        var nueva = !_vistas.TryGetValue(s, out var vista);
        if (nueva)
        {
            vista = s.Crear();
            vista.EstadoCambiado += (_, texto) => _estadoAccion.Text = $"{Formato.Hora(DateTime.Now)} · {texto}";
            _vistas[s] = vista;
            vista.AplicarPermisos();
        }

        _contenido.SuspendLayout();
        _contenido.Controls.Clear();
        _contenido.Controls.Add(vista!);
        _contenido.ResumeLayout(true);
        Text = $"AutoGestión · {s.Titulo}";

        if (nueva) await vista!.AlMostrarPrimeraVezAsync();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F5 && _actual is not null && _vistas.TryGetValue(_actual, out var v))
        {
            _ = v.RecargarAsync();
            return true;
        }
        if (keyData == Keys.F1)
        {
            MostrarAyuda();
            return true;
        }
        for (var i = 0; i < _secciones.Count && i < 9; i++)
        {
            if (keyData == (Keys.Control | (Keys.D1 + i)))
            {
                _ = MostrarSeccionAsync(_secciones[i]);
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ActualizarIdentidad()
    {
        _usuario.Text = $"👤 {_ctx.Sesion.Usuario} · {_ctx.Sesion.RolPrincipal}";
        _usuario.AccessibleName = $"Usuario {_ctx.Sesion.Usuario}, rol {_ctx.Sesion.RolPrincipal}";
        _avisoMostrado = false;
        _avisoSesion.Visible = false;
        ActualizarSesion();
    }

    private void ActualizarSesion()
    {
        var restante = _ctx.Sesion.TiempoRestante;
        _sesion.Text = $"⏱ Sesión: {Formato.Duracion(restante)}";

        if (restante <= TimeSpan.FromMinutes(2) && restante > TimeSpan.Zero)
        {
            _sesion.ForeColor = ColorTranslator.FromHtml("#FDE68A");
            if (!_avisoMostrado)
            {
                _avisoMostrado = true;
                _textoAvisoSesion.Text = "⚠ Su sesión vence en menos de 2 minutos. Guarde su trabajo; luego deberá iniciar sesión otra vez (no hay renovación automática).";
                _avisoSesion.Visible = true;
            }
        }
        else
        {
            _sesion.ForeColor = ColorTranslator.FromHtml("#C7D2FE");
        }

        if (restante == TimeSpan.Zero && !_reautenticando && !_cerrandoPorSesion && Visible)
            Reautenticar("Su sesión de 30 minutos terminó. Inicie sesión de nuevo para continuar; sus datos escritos se conservan.");
    }

    private void AlExpirarSesion(object? sender, ErrorApi error)
    {
        if (IsDisposed) return;
        BeginInvoke(() =>
        {
            if (!_reautenticando && !_cerrandoPorSesion)
                Reautenticar("Su sesión venció o no es válida. Inicie sesión de nuevo; sus datos escritos se conservan.");
        });
    }

    /// <summary>
    /// No hay refresh token utilizable: ante un 401 se pide iniciar sesión otra vez
    /// sin cerrar la ventana, para no perder lo que la persona estaba escribiendo.
    /// </summary>
    private void Reautenticar(string aviso)
    {
        _reautenticando = true;
        _reloj.Stop();
        var usuarioPrevio = _ctx.Sesion.Usuario;
        _ctx.Sesion.Cerrar();
        _estadoConexion.Text = "● Sesión vencida";
        _estadoConexion.ForeColor = Tema.AdvertenciaTexto;

        using var login = new LoginForm(_ctx, aviso, usuarioPrevio, esReautenticacion: true);
        var r = login.ShowDialog(this);
        _reautenticando = false;

        if (r == DialogResult.OK)
        {
            _estadoConexion.Text = $"● Servidor: {_ctx.Config.BaseUrl}";
            _estadoConexion.ForeColor = Tema.ExitoTexto;
            ActualizarIdentidad();
            foreach (var v in _vistas.Values) v.AplicarPermisos();
            _estadoAccion.Text = $"{Formato.Hora(DateTime.Now)} · Sesión renovada. Repita la última acción si no se completó.";
            _reloj.Start();
        }
        else
        {
            _cerrandoPorSesion = true;
            SolicitoCerrarSesion = true;
            Close();
        }
    }

    private void CerrarSesion()
    {
        if (HayCambiosSinGuardar() &&
            MessageBox.Show(this, "Hay datos escritos sin guardar en un formulario. Si cierra la sesión, se perderán.\n\n¿Desea cerrar la sesión de todos modos?",
                "Cerrar sesión", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        _cerrandoPorSesion = true;
        SolicitoCerrarSesion = true;
        _ctx.Sesion.Cerrar();
        Close();
    }

    private void AlCerrar(object? sender, FormClosingEventArgs e)
    {
        if (_cerrandoPorSesion || e.CloseReason == CloseReason.WindowsShutDown) return;
        if (HayCambiosSinGuardar() &&
            MessageBox.Show(this, "Hay datos escritos sin guardar. Si sale, se perderán.\n\n¿Desea salir de todos modos?",
                "Salir de AutoGestión", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            e.Cancel = true;
        }
    }

    private bool HayCambiosSinGuardar() => _vistas.Values.Any(v => v.TieneCambiosSinGuardar);

    private void MostrarAyuda()
    {
        using var ayuda = new AyudaForm();
        ayuda.ShowDialog(this);
    }

    private void AgregarSeccion(Seccion s) => _secciones.Add(s);
}
