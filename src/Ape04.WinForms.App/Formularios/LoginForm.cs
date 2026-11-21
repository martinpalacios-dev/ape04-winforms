using Ape04.WinForms.Api.Http;
using Ape04.WinForms.App.UI;

namespace Ape04.WinForms.App.Formularios;

/// <summary>
/// Inicio de sesión: POST /oauth/token por NGINX (sin cabecera Authorization) y
/// GET /api/identidad para conocer usuario y rol. La contraseña se borra del
/// campo tras cada intento y el token solo vive en memoria.
/// Diseño adaptable: letras, campos, botones y tarjeta escalan con la ventana;
/// en ventanas angostas se oculta el panel de marca.
/// </summary>
public sealed class LoginForm : Form
{
    private readonly Contexto _ctx;
    private readonly CampoFormulario _usuario;
    private readonly CampoFormulario _contrasena;
    private readonly CheckBox _mostrar;
    private readonly Label _mayusculas;
    private readonly BannerMensaje _banner;
    private readonly Button _ingresar;
    private readonly Button _salir;
    private readonly bool _esReautenticacion;
    private CancellationTokenSource? _cts;
    private bool _enCurso;

    // Elementos que se reubican o escalan.
    private readonly Panel _marca;
    private readonly FlowLayoutPanel _pilaMarca;
    private readonly Label _logo, _nombre, _lema;
    private readonly Panel _derecha;
    private readonly Tarjeta _tarjeta;
    private readonly FlowLayoutPanel _pila;
    private readonly Label _titulo, _subtitulo, _servidor;
    private readonly Dictionary<(string, float, FontStyle), Font> _fuentes = new();
    private float _escala = -1;
    private bool _distribuyendo;

    public LoginForm(Contexto ctx, string? aviso = null, string? usuarioPrevio = null, bool esReautenticacion = false)
    {
        _ctx = ctx;
        _esReautenticacion = esReautenticacion;
        Text = esReautenticacion ? "AutoGestión · Vuelva a iniciar sesión" : "AutoGestión · Iniciar sesión";
        StartPosition = esReautenticacion ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = !esReautenticacion;
        ClientSize = new Size(S(960), S(640));
        MinimumSize = new Size(S(480), S(560));
        BackColor = Tema.Fondo;
        Font = Tema.Normal;
        KeyPreview = true;
        ShowInTaskbar = !esReautenticacion;

        // ----- Panel de marca (izquierda): solo logo, nombre y lema -----
        _marca = new Panel { Dock = DockStyle.Left, Width = S(360), BackColor = Tema.Primario };
        _logo = Tema.Etiquetar("🚗", Tema.Normal, Color.White);
        _nombre = Tema.Etiquetar("AutoGestión", Tema.Marca, Color.White);
        _lema = Tema.Etiquetar("Administración de vehículos, compradores y ventas", Tema.Normal, ColorTranslator.FromHtml("#C7D2FE"));
        _pilaMarca = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Tema.Primario
        };
        _pilaMarca.Controls.AddRange(new Control[] { _logo, _nombre, _lema });
        _marca.Controls.Add(_pilaMarca);

        // ----- Formulario (derecha) -----
        _tarjeta = new Tarjeta();
        _titulo = Tema.Etiquetar(esReautenticacion ? "Vuelva a iniciar sesión" : "Iniciar sesión", Tema.Titulo, Tema.Texto);
        _subtitulo = Tema.Etiquetar("Use su cuenta de administración.", Tema.Normal, Tema.TextoSecundario);

        _banner = new BannerMensaje { Dock = DockStyle.None };

        _usuario = new CampoFormulario("usuario", "Usuario", "Por ejemplo: usuario_admin", 60);
        FiltrosEntrada.Aplicar(_usuario.Caja, t => t.Replace(" ", ""), c => !char.IsWhiteSpace(c));

        _contrasena = new CampoFormulario("contrasena", "Contraseña", "Distingue mayúsculas y minúsculas.", 100);
        _contrasena.Caja.UseSystemPasswordChar = true;

        _mostrar = new CheckBox { Text = "Mostrar contraseña", AutoSize = true, ForeColor = Tema.TextoSecundario };
        _mostrar.CheckedChanged += (_, _) => _contrasena.Caja.UseSystemPasswordChar = !_mostrar.Checked;

        _mayusculas = Tema.Etiquetar("⚠ Bloq Mayús está activado", Tema.Pequena, Tema.AdvertenciaTexto);
        _mayusculas.Visible = false;
        _contrasena.Caja.KeyUp += (_, _) => _mayusculas.Visible = Control.IsKeyLocked(Keys.CapsLock);
        _contrasena.Caja.Enter += (_, _) => _mayusculas.Visible = Control.IsKeyLocked(Keys.CapsLock);

        _ingresar = Tema.BotonPrimario("Ingresar");
        _ingresar.AutoSize = false;
        _ingresar.Click += async (_, _) => await IngresarAsync();

        _salir = Tema.BotonSecundario(esReautenticacion ? "Cancelar y salir" : "Salir");
        _salir.AutoSize = false;
        _salir.Click += (_, _) => Cancelar();

        _servidor = Tema.Etiquetar($"Servidor: {ctx.Config.BaseUrl} ({ctx.Config.Origen})", Tema.Pequena, Tema.TextoSecundario);

        _pila = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Tema.Superficie
        };
        _pila.Controls.AddRange(new Control[] { _titulo, _subtitulo, _banner, _usuario, _contrasena, _mostrar, _mayusculas, _ingresar, _salir, _servidor });
        _tarjeta.Controls.Add(_pila);

        // Zona derecha con desplazamiento: si la ventana es muy baja, se puede bajar hasta los botones.
        _derecha = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fondo, AutoScroll = true };
        _derecha.Controls.Add(_tarjeta);

        Controls.Add(_derecha);
        Controls.Add(_marca);

        AcceptButton = _ingresar;
        _usuario.Texto = usuarioPrevio ?? "";
        if (!string.IsNullOrWhiteSpace(aviso)) _banner.Advertencia(aviso);

        // Diseño adaptable: se recalcula al cambiar el tamaño de la ventana o del contenido
        // (por ejemplo, cuando aparece un aviso de error).
        Resize += (_, _) => Distribuir();
        _pila.SizeChanged += (_, _) => Distribuir();
        _pilaMarca.SizeChanged += (_, _) => Distribuir();
        Load += (_, _) => Distribuir();

        Shown += (_, _) =>
        {
            if (string.IsNullOrEmpty(_usuario.Texto)) _usuario.Caja.Focus();
            else _contrasena.Caja.Focus();
        };
        FormClosing += (_, _) => _cts?.Cancel();
    }

    /// <summary>Escala un valor de 96 ppp a la densidad real de la pantalla (125 %, 150 %…).</summary>
    private int S(int valor) => (int)Math.Round(valor * DeviceDpi / 96f);

    private int E(int valor) => (int)Math.Round(S(valor) * _escala);

    private Font F(string familia, float puntos, FontStyle estilo = FontStyle.Regular)
    {
        var tam = (float)Math.Round(puntos * _escala * 2, MidpointRounding.AwayFromZero) / 2f; // pasos de 0,5 pt
        var clave = (familia, tam, estilo);
        if (!_fuentes.TryGetValue(clave, out var f))
            _fuentes[clave] = f = new Font(familia, tam, estilo);
        return f;
    }

    /// <summary>
    /// Diseño adaptable:
    /// - Escala (1,0 a 1,5) según el tamaño de la ventana: letras, campos y botones crecen en pantallas grandes.
    /// - Punto de quiebre: por debajo de 820 px se oculta el panel de marca.
    /// - La tarjeta toma el alto de su contenido y queda centrada; el bloque de marca, centrado en vertical.
    /// </summary>
    private void Distribuir()
    {
        if (_distribuyendo || _pila is null || ClientSize.Width == 0) return;
        _distribuyendo = true;
        try
        {
            SuspendLayout();
            var ancho = ClientSize.Width;
            var alto = ClientSize.Height;

            var escala = (float)Math.Round(Math.Clamp(Math.Min(ancho / (float)S(1000), alto / (float)S(680)), 1f, 1.5f) * 10) / 10f;
            if (Math.Abs(escala - _escala) > 0.01f)
            {
                _escala = escala;
                AplicarEscala();
            }

            // Panel de marca
            _marca.Visible = ancho >= S(820);
            if (_marca.Visible)
            {
                _marca.Width = Math.Clamp((int)(ancho * 0.36), S(300), S(640));
                var util = _marca.Width - 2 * E(40);
                _lema.MaximumSize = new Size(util, 0);
                _nombre.MaximumSize = new Size(util, 0);
                _pilaMarca.Location = new Point(E(40), Math.Max(E(40), (alto - _pilaMarca.Height) / 2));
            }

            // Tarjeta
            var zona = ancho - (_marca.Visible ? _marca.Width : 0);
            var margen = S(24);
            _tarjeta.Padding = new Padding(E(36), E(30), E(36), E(28));
            _tarjeta.Width = Math.Clamp(zona - 2 * margen, S(320), E(480));
            var utilTarjeta = _tarjeta.Width - _tarjeta.Padding.Horizontal;
            foreach (var c in new Control[] { _banner, _usuario, _contrasena, _ingresar, _salir }) c.Width = utilTarjeta;
            foreach (var l in new[] { _subtitulo, _mayusculas, _servidor, _titulo }) l.MaximumSize = new Size(utilTarjeta, 0);
            _pila.Location = new Point(_tarjeta.Padding.Left, _tarjeta.Padding.Top);
            _tarjeta.Height = _pila.PreferredSize.Height + _tarjeta.Padding.Vertical;

            var x = Math.Max(margen, (zona - _tarjeta.Width) / 2);
            var y = Math.Max(margen, (alto - _tarjeta.Height) / 2);
            _tarjeta.Location = new Point(x - _derecha.HorizontalScroll.Value, y - _derecha.VerticalScroll.Value);
            _derecha.AutoScrollMinSize = new Size(_tarjeta.Width + 2 * margen, _tarjeta.Height + 2 * margen);
        }
        finally
        {
            ResumeLayout(true);
            _distribuyendo = false;
        }
    }

    private void AplicarEscala()
    {
        const string ui = "Segoe UI";
        const string semi = "Segoe UI Semibold";

        _logo.Font = F("Segoe UI Emoji", 34f);
        _nombre.Font = F(semi, 24f);
        _nombre.Margin = new Padding(0, E(8), 0, 0);
        _lema.Font = F(ui, 11.5f);
        _lema.Margin = new Padding(0, E(6), 0, 0);

        _titulo.Font = F(semi, 18f);
        _titulo.Margin = new Padding(0);
        _subtitulo.Font = F(ui, 10.5f);
        _subtitulo.Margin = new Padding(0, E(2), 0, E(20));
        _banner.Margin = new Padding(0, 0, 0, E(12));

        foreach (var c in new[] { _usuario, _contrasena })
        {
            c.Escalar(F(semi, 10f), F(ui, 11f), F(ui, 9f));
            c.Margin = new Padding(0, 0, 0, E(12));
        }

        _mostrar.Font = F(ui, 9.5f);
        _mostrar.Margin = new Padding(0, 0, 0, E(6));
        _mayusculas.Font = F(ui, 9f);
        _mayusculas.Margin = new Padding(0, 0, 0, E(6));

        _ingresar.Font = F(semi, 11f);
        _ingresar.Height = E(46);
        _ingresar.Margin = new Padding(0, E(10), 0, E(10));
        _salir.Font = F(semi, 10.5f);
        _salir.Height = E(42);
        _salir.Margin = new Padding(0);

        _servidor.Font = F(ui, 9f);
        _servidor.Margin = new Padding(0, E(14), 0, 0);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Cancelar();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Cancelar()
    {
        if (_enCurso)
        {
            _cts?.Cancel(); // Esc o Cancelar detienen una verificación en curso
            return;
        }
        DialogResult = DialogResult.Cancel;
        Close();
    }

    private async Task IngresarAsync()
    {
        if (_enCurso) return; // evita el doble envío

        _usuario.MostrarError(string.IsNullOrWhiteSpace(_usuario.Texto) ? "Escriba su usuario." : null);
        _contrasena.MostrarError(string.IsNullOrEmpty(_contrasena.Caja.Text) ? "Escriba su contraseña." : null);
        if (_usuario.TieneError) { _usuario.Caja.Focus(); return; }
        if (_contrasena.TieneError) { _contrasena.Caja.Focus(); return; }

        _enCurso = true;
        _banner.Ocultar();
        Bloquear(true);
        _cts = new CancellationTokenSource();
        var contrasena = _contrasena.Caja.Text;
        _contrasena.Caja.Clear(); // la contraseña no permanece en el campo

        try
        {
            var r = await _ctx.Auth.IniciarSesionAsync(_usuario.Texto, contrasena, _cts.Token);
            if (r.Exito)
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            if (r.FueCancelado)
            {
                _banner.Informacion("Se canceló el inicio de sesión.");
                return;
            }

            _banner.Error(r.Error!, r.Error!.EsRecuperable ? () => _ingresar.PerformClick() : null);
            if (r.Error!.Tipo == TipoError.NoAutenticado)
                _contrasena.MostrarError("Verifique el usuario y la contraseña e inténtelo de nuevo.");
        }
        finally
        {
            _enCurso = false;
            Bloquear(false);
            _cts?.Dispose();
            _cts = null;
            if (DialogResult != DialogResult.OK) _contrasena.Caja.Focus();
        }
    }

    private void Bloquear(bool bloqueado)
    {
        _usuario.Habilitar(!bloqueado);
        _contrasena.Habilitar(!bloqueado);
        _mostrar.Enabled = !bloqueado;
        _ingresar.Enabled = !bloqueado;
        _ingresar.Text = bloqueado ? "Verificando credenciales…" : "Ingresar";
        _salir.Text = bloqueado ? "Cancelar verificación (Esc)" : (_esReautenticacion ? "Cancelar y salir" : "Salir");
        UseWaitCursor = bloqueado;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            foreach (var f in _fuentes.Values) f.Dispose();
        base.Dispose(disposing);
    }
}
