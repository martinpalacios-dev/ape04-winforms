using Ape04.WinForms.Api.Http;
using Ape04.WinForms.Api.Modelos;
using Ape04.WinForms.Api.Validacion;
using Ape04.WinForms.App.UI;

namespace Ape04.WinForms.App.Vistas;

/// <summary>
/// Ventas: SOLO consulta (GET /api/ventas y GET /api/ventas/{id}). Esta app no tiene
/// botones ni métodos de registro de ventas: esa función es exclusiva de la PWA. Prueba P06.
/// </summary>
public sealed class VentasView : VistaBase
{
    private const int TamanoPagina = 20;

    private static readonly (string Texto, string? Valor)[] Estados =
    {
        ("Todos los estados", null),
        ("✓ Completada", "COMPLETADA"),
        ("◷ Pendiente", "PENDIENTE"),
        ("◔ En revisión", "EN_REVISION"),
        ("✕ Fallida", "FALLIDA")
    };

    private readonly DataGridView _tabla;
    private readonly PanelEstado _estadoLista;
    private readonly ComboBox _filtroEstado;
    private readonly Button _anterior, _siguiente, _actualizar;
    private readonly Label _rango;
    private readonly Label _notaRol;

    private readonly TextBox _idBuscar;
    private readonly Button _consultar;
    private readonly BannerMensaje _bannerDetalle;
    private readonly TableLayoutPanel _detalle;
    private readonly Label _detalleVacio;
    private readonly Dictionary<string, Label> _valores = new();

    private int _offset;
    private int _total;
    private string? _estado;
    private CancellationTokenSource? _ctsDetalle;

    public override string Titulo => "Ventas";
    public override string Descripcion => "Consulta de ventas registradas desde la app móvil (FastAPI a través de NGINX).";

    public VentasView(Contexto ctx) : base(ctx)
    {
        var aviso = new BannerMensaje();
        aviso.Informacion("Las ventas se registran únicamente desde la app móvil (PWA). Aquí puede consultarlas y revisar su estado.", cerrable: false);

        // ===== Lista =====
        _filtroEstado = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Tema.Normal,
            Width = 190,
            Margin = new Padding(0, 9, 8, 0),
            AccessibleName = "Filtrar por estado"
        };
        foreach (var (texto, _) in Estados) _filtroEstado.Items.Add(texto);
        _filtroEstado.SelectedIndex = 0;
        _filtroEstado.SelectionChangeCommitted += async (_, _) =>
        {
            _estado = Estados[_filtroEstado.SelectedIndex].Valor;
            await CargarAsync(0);
        };

        var ayudaEstados = Tema.BotonSecundario("?");
        ayudaEstados.AutoSize = false;
        ayudaEstados.MinimumSize = new Size(Tema.AltoBoton, Tema.AltoBoton);
        ayudaEstados.Size = new Size(Tema.AltoBoton, Tema.AltoBoton);
        ayudaEstados.Padding = new Padding(0);
        ayudaEstados.Margin = new Padding(0, 0, 8, 0);
        ayudaEstados.AccessibleName = "Qué significa cada estado";
        var tip = new ToolTip { AutoPopDelay = 20000, InitialDelay = 200, IsBalloon = false, ToolTipTitle = "Estados de una venta" };
        tip.SetToolTip(ayudaEstados, string.Join(Environment.NewLine,
            new[] { "COMPLETADA", "PENDIENTE", "EN_REVISION", "FALLIDA" }
                .Select(e => $"{Formato.InsigniaVenta(e).Texto}: {Formato.DescripcionEstadoVenta(e)}")));
        ayudaEstados.Click += (_, _) => tip.Show(tip.GetToolTip(ayudaEstados), ayudaEstados, 0, ayudaEstados.Height + 4, 15000);

        _anterior = Tema.BotonSecundario("‹  Anterior");
        _anterior.Margin = new Padding(0, 0, 8, 0);
        _anterior.Click += async (_, _) => await CargarAsync(Math.Max(0, _offset - TamanoPagina));
        _siguiente = Tema.BotonSecundario("Siguiente  ›");
        _siguiente.Margin = new Padding(0, 0, 8, 0);
        _siguiente.Click += async (_, _) => await CargarAsync(_offset + TamanoPagina);
        _actualizar = Tema.BotonSecundario("⟳  Actualizar (F5)");
        _actualizar.Margin = new Padding(0, 0, 8, 0);
        _actualizar.Click += async (_, _) => await RecargarAsync();
        _anterior.Enabled = _siguiente.Enabled = false;
        _rango = CrearContador();

        var barra = CrearBarra();
        barra.Controls.AddRange(new Control[] { _filtroEstado, ayudaEstados, _anterior, _siguiente, _actualizar, _rango });

        _notaRol = Tema.Etiquetar("", Tema.Pequena, Tema.InfoTexto);
        _notaRol.Dock = DockStyle.Top;
        _notaRol.Visible = false;
        _notaRol.Padding = new Padding(0, 0, 0, 8);

        _tabla = EstiloTabla.Crear();
        _tabla.AccessibleName = "Tabla de ventas";
        _tabla.Columns.AddRange(
            EstiloTabla.Columna(nameof(Venta.Id), "Venta", 45, derecha: true),
            EstiloTabla.Columna(nameof(Venta.VehiculoId), "Vehículo", 55, derecha: true),
            EstiloTabla.Columna(nameof(Venta.CompradorId), "Comprador", 60, derecha: true),
            EstiloTabla.Columna(nameof(Venta.PrecioAcordado), "Precio acordado", 85, derecha: true),
            EstiloTabla.Columna(nameof(Venta.Estado), "Estado", 95),
            EstiloTabla.Columna(nameof(Venta.Notificacion), "Notificación", 85),
            EstiloTabla.Columna(nameof(Venta.FechaUtc), "Fecha (hora local)", 95));
        _tabla.CellFormatting += FormatearCelda;
        EstiloTabla.PintarInsignias(_tabla, nameof(Venta.Estado), Formato.InsigniaVenta);

        _estadoLista = new PanelEstado();
        var zonaTabla = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie };
        zonaTabla.Controls.Add(_estadoLista);
        zonaTabla.Controls.Add(_tabla);

        var tituloLista = Tema.Etiquetar("Listado", Tema.Subtitulo, Tema.Texto);
        tituloLista.Dock = DockStyle.Top;
        tituloLista.Padding = new Padding(0, 0, 0, 10);

        var tarjetaLista = new Tarjeta { Dock = DockStyle.Fill };
        tarjetaLista.Controls.Add(zonaTabla);
        tarjetaLista.Controls.Add(_notaRol);
        tarjetaLista.Controls.Add(barra);
        tarjetaLista.Controls.Add(tituloLista);

        // ===== Consulta individual =====
        var tituloDetalle = Tema.Etiquetar("Consultar una venta", Tema.Subtitulo, Tema.Texto);
        tituloDetalle.Margin = new Padding(0);
        var subDetalle = Tema.Etiquetar("Escriba el número de venta o elija una fila (doble clic consulta al servidor).", Tema.Pequena, Tema.TextoSecundario);
        subDetalle.MaximumSize = new Size(330, 0);
        subDetalle.Margin = new Padding(0, 2, 0, 12);

        var (cajaId, idBuscar) = CrearCajaBusqueda("N.º de venta", 150, "Número de venta");
        _idBuscar = idBuscar;
        _idBuscar.MaxLength = 9;
        FiltrosEntrada.Aplicar(_idBuscar, t => Reglas.NormalizarDigitos(t, 9), FiltrosEntrada.EsDigito);
        _idBuscar.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await ConsultarAsync(); } };
        _consultar = Tema.BotonPrimario("Consultar");
        _consultar.Click += async (_, _) => await ConsultarAsync();
        var filaBuscar = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Tema.Superficie, Margin = new Padding(0, 0, 0, 12) };
        filaBuscar.Controls.Add(cajaId);
        filaBuscar.Controls.Add(_consultar);

        _tabla.SelectionChanged += (_, _) =>
        {
            if (_tabla.CurrentRow?.DataBoundItem is Venta v && _tabla.Focused)
            {
                _idBuscar.Text = v.Id.ToString();
                MostrarDetalle(v, "Datos del listado. Pulse «Consultar» para leer el estado actual del servidor.");
            }
        };
        _tabla.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await ConsultarAsync(); };

        _bannerDetalle = new BannerMensaje { Dock = DockStyle.None, Width = 340 };

        _detalleVacio = Tema.Etiquetar("Aún no ha seleccionado ninguna venta.", Tema.Normal, Tema.TextoSecundario);
        _detalleVacio.Margin = new Padding(0, 8, 0, 0);

        _detalle = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            Width = 340,
            BackColor = Tema.Superficie,
            Visible = false,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.None,
            Margin = new Padding(0, 4, 0, 0)
        };
        _detalle.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        _detalle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var (clave, titulo) in new[]
                 {
                     ("id", "Venta"), ("estado", "Estado"), ("precio", "Precio acordado"), ("vehiculo", "Vehículo"),
                     ("comprador", "Comprador"), ("notificacion", "Notificación"), ("fecha", "Fecha local"),
                     ("fechaUtc", "Fecha UTC"), ("operacion", "Operación")
                 })
        {
            var etiqueta = Tema.Etiquetar(titulo, Tema.Etiqueta, Tema.TextoSecundario);
            etiqueta.Margin = new Padding(0, 6, 8, 6);
            var valor = Tema.Etiquetar("—", Tema.Normal, Tema.Texto);
            valor.Margin = new Padding(0, 6, 0, 6);
            valor.MaximumSize = new Size(210, 0);
            _detalle.Controls.Add(etiqueta);
            _detalle.Controls.Add(valor);
            _valores[clave] = valor;
        }
        _valores["id"].Font = Tema.Subtitulo;
        _valores["estado"].Font = Tema.Negrita;
        _valores["operacion"].Font = Tema.Monoespaciada;

        var pilaDetalle = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Tema.Superficie };
        pilaDetalle.Controls.AddRange(new Control[] { tituloDetalle, subDetalle, filaBuscar, _bannerDetalle, _detalleVacio, _detalle });

        var tarjetaDetalle = new Tarjeta { Dock = DockStyle.Fill };
        tarjetaDetalle.Controls.Add(pilaDetalle);

        var rejilla = CrearRejillaAdaptable(tarjetaLista, tarjetaDetalle);

        var envoltorioAviso = new Panel { Dock = DockStyle.Top, BackColor = Tema.Fondo, Height = aviso.Height + 16 };
        envoltorioAviso.Controls.Add(aviso);
        aviso.Dock = DockStyle.Top;
        aviso.SizeChanged += (_, _) => envoltorioAviso.Height = aviso.Height + 16;

        Controls.Add(rejilla);
        Controls.Add(envoltorioAviso);
        Controls.Add(CrearEncabezado());
    }

    public override void AplicarPermisos()
    {
        // GET /api/ventas: CONSULTA y ADMIN ven todas; OPERADOR solo las suyas.
        var soloPropias = Ctx.Sesion.TieneRol("OPERADOR") && !Ctx.Sesion.TieneRol("ADMIN");
        _notaRol.Text = "ℹ Con su rol (OPERADOR) el servidor muestra solo las ventas que usted registró.";
        _notaRol.Visible = soloPropias;
    }

    public override Task RecargarAsync() => CargarAsync(_offset);

    private async Task CargarAsync(int offset)
    {
        var ct = NuevaCarga();
        var textoEstado = _estado is null ? "" : $" en estado {Formato.InsigniaVenta(_estado).Texto}";
        _estadoLista.MostrarCargando("Cargando ventas" + textoEstado);
        _anterior.Enabled = _siguiente.Enabled = _actualizar.Enabled = _filtroEstado.Enabled = false;

        var r = await Ctx.Ventas.ListarAsync(_estado, TamanoPagina, offset, ct);
        if (ct.IsCancellationRequested || r.FueCancelado) return;

        _actualizar.Enabled = _filtroEstado.Enabled = true;
        if (!r.Exito)
        {
            _tabla.DataSource = null;
            _rango.Text = "";
            _anterior.Enabled = _offset > 0;
            _siguiente.Enabled = _offset + TamanoPagina < _total;
            _estadoLista.MostrarError(r.Error!, () => _ = CargarAsync(offset));
            InformarEstado($"Error al listar ventas ({r.Error!.DetalleTecnicoCorto()})");
            return;
        }

        var pagina = r.Valor!;
        _total = pagina.Total;
        if (pagina.Items.Count == 0 && _total > 0 && offset > 0)
        {
            await CargarAsync(Math.Max(0, (_total - 1) / TamanoPagina * TamanoPagina));
            return;
        }

        _offset = offset;
        _tabla.DataSource = pagina.Items;
        var desde = pagina.Items.Count == 0 ? 0 : _offset + 1;
        var hasta = _offset + pagina.Items.Count;
        _rango.Text = $"Mostrando {desde}–{hasta} de {_total} · actualizado {Formato.Hora(DateTime.Now)}";
        _anterior.Enabled = _offset > 0;
        _siguiente.Enabled = hasta < _total;

        if (pagina.Items.Count == 0)
        {
            if (_estado is null)
                _estadoLista.MostrarVacio("Aún no hay ventas", "Cuando se registre una venta desde la app móvil aparecerá aquí.");
            else
                _estadoLista.MostrarVacio($"No hay ventas en estado {Formato.InsigniaVenta(_estado).Texto}", "Elija otro estado o «Todos los estados».",
                    "Ver todos los estados", () =>
                    {
                        _filtroEstado.SelectedIndex = 0;
                        _estado = null;
                        _ = CargarAsync(0);
                    });
        }
        else
        {
            _estadoLista.Ocultar();
        }
        InformarEstado($"GET /api/ventas?limit={TamanoPagina}&offset={_offset}{(_estado is null ? "" : "&estado=" + _estado)} → HTTP {r.Status} · total {_total}");
    }

    private void FormatearCelda(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _tabla.Rows[e.RowIndex].DataBoundItem is not Venta v) return;
        switch (_tabla.Columns[e.ColumnIndex].Name)
        {
            case nameof(Venta.PrecioAcordado):
                e.Value = Formato.Dinero(v.PrecioAcordado, v.Moneda);
                e.FormattingApplied = true;
                break;
            case nameof(Venta.Notificacion):
                e.Value = Formato.Notificacion(v.Estado, v.Notificacion);
                e.FormattingApplied = true;
                break;
            case nameof(Venta.FechaUtc):
                e.Value = Formato.FechaLocal(v.FechaUtc);
                e.FormattingApplied = true;
                break;
        }
    }

    private async Task ConsultarAsync()
    {
        _bannerDetalle.Ocultar();
        if (!int.TryParse(_idBuscar.Text, out var id) || id <= 0)
        {
            _bannerDetalle.ErrorTexto("Escriba un número de venta válido (solo números, mayor que 0).");
            _idBuscar.Focus();
            return;
        }

        _ctsDetalle?.Cancel();
        _ctsDetalle = new CancellationTokenSource();
        var ct = _ctsDetalle.Token;

        _consultar.Enabled = false;
        _consultar.Text = "Consultando…";
        try
        {
            var r = await Ctx.Ventas.ObtenerAsync(id, ct);
            if (ct.IsCancellationRequested || r.FueCancelado) return;

            if (r.Exito)
            {
                MostrarDetalle(r.Valor!, null);
                _bannerDetalle.Exito($"Estado actual leído del servidor (GET /api/ventas/{id} → HTTP {r.Status}) a las {Formato.Hora(DateTime.Now)}.");
                InformarEstado($"GET /api/ventas/{id} → HTTP {r.Status} · {r.Valor!.Estado}");
            }
            else
            {
                if (r.Error!.Tipo == TipoError.NoEncontrado)
                {
                    _detalle.Visible = false;
                    _detalleVacio.Text = $"No existe la venta #{id}.";
                    _detalleVacio.Visible = true;
                }
                _bannerDetalle.Error(r.Error!, () => _ = ConsultarAsync());
                InformarEstado($"GET /api/ventas/{id} → {r.Error!.DetalleTecnicoCorto()}");
            }
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                _consultar.Enabled = true;
                _consultar.Text = "Consultar";
            }
        }
    }

    private void MostrarDetalle(Venta v, string? nota)
    {
        var (textoEstado, _, frente) = Formato.InsigniaVenta(v.Estado);
        _valores["id"].Text = $"#{v.Id}";
        _valores["estado"].Text = textoEstado;
        _valores["estado"].ForeColor = frente;
        _valores["precio"].Text = Formato.Dinero(v.PrecioAcordado, v.Moneda);
        _valores["vehiculo"].Text = $"#{v.VehiculoId}";
        _valores["comprador"].Text = $"#{v.CompradorId}";
        _valores["notificacion"].Text = Formato.Notificacion(v.Estado, v.Notificacion);
        _valores["fecha"].Text = Formato.FechaLocal(v.FechaUtc);
        _valores["fechaUtc"].Text = v.FechaUtc ?? "—";
        _valores["operacion"].Text = v.OperacionId ?? "—";
        _detalleVacio.Visible = false;
        _detalle.Visible = true;
        if (nota is not null) _bannerDetalle.Informacion(nota);
    }
}
