using Ape04.WinForms.Api.Http;
using Ape04.WinForms.Api.Modelos;
using Ape04.WinForms.Api.Validacion;
using Ape04.WinForms.App.UI;

namespace Ape04.WinForms.App.Vistas;

/// <summary>
/// Vehículos: listado real (GET /api/vehiculos, filtro ?marca=) y registro
/// (POST /api/vehiculos). Pruebas P02 y P03.
/// </summary>
public sealed class VehiculosView : VistaBase
{
    private readonly DataGridView _tabla;
    private readonly PanelEstado _estadoLista;
    private readonly TextBox _filtro;
    private readonly Button _buscar;
    private readonly Button _quitarFiltro;
    private readonly Button _actualizar;
    private readonly Label _contador;

    private readonly CampoFormulario _marca, _modelo, _placa, _chasis, _anio, _color, _precio;
    private readonly CampoFormulario[] _campos;
    private readonly BannerMensaje _banner;
    private readonly PanelConfirmacion _confirmacion;
    private readonly Button _guardar;
    private readonly Button _limpiar;
    private readonly Label _notaPermiso;
    private bool _guardando;
    private string? _filtroAplicado;
    private List<Vehiculo> _catalogo = new(); // último catálogo completo (sin filtro)

    public override string Titulo => "Vehículos";
    public override string Descripcion => "Catálogo real de la API Java (dos instancias balanceadas por NGINX).";
    public override bool TieneCambiosSinGuardar => _campos.Any(c => c.Texto.Length > 0);

    public VehiculosView(Contexto ctx) : base(ctx)
    {
        // ===== Lista =====
        var (cajaFiltro, filtro) = CrearCajaBusqueda("Filtrar por marca (p. ej. Kia)", 240, "Filtrar por marca");
        _filtro = filtro;
        _filtro.MaxLength = 40;
        FiltrosEntrada.Aplicar(_filtro, t => Reglas.NormalizarMarcaModelo(t, 40), FiltrosEntrada.EsMarcaModelo);
        _filtro.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await BuscarAsync(); }
            if (e.KeyCode == Keys.Escape && _filtro.Text.Length > 0) { e.SuppressKeyPress = true; await QuitarFiltroAsync(); }
        };

        _buscar = Tema.BotonPrimario("Buscar");
        _buscar.Margin = new Padding(0, 0, 8, 0);
        _buscar.Click += async (_, _) => await BuscarAsync();
        _quitarFiltro = Tema.BotonSecundario("Quitar filtro");
        _quitarFiltro.Margin = new Padding(0, 0, 8, 0);
        _quitarFiltro.Enabled = false;
        _quitarFiltro.Click += async (_, _) => await QuitarFiltroAsync();
        _actualizar = Tema.BotonSecundario("⟳  Actualizar (F5)");
        _actualizar.Margin = new Padding(0, 0, 8, 0);
        _actualizar.Click += async (_, _) => await RecargarAsync();
        _contador = CrearContador();

        var barra = CrearBarra();
        barra.Controls.AddRange(new Control[] { cajaFiltro, _buscar, _quitarFiltro, _actualizar, _contador });

        _tabla = EstiloTabla.Crear();
        _tabla.AccessibleName = "Tabla de vehículos";
        _tabla.Columns.AddRange(
            EstiloTabla.Columna(nameof(Vehiculo.IdVehiculo), "ID", 45, derecha: true),
            EstiloTabla.Columna(nameof(Vehiculo.Marca), "Marca", 85),
            EstiloTabla.Columna(nameof(Vehiculo.Modelo), "Modelo", 85),
            EstiloTabla.Columna(nameof(Vehiculo.Placa), "Placa", 75),
            EstiloTabla.Columna(nameof(Vehiculo.Chasis), "Chasis", 150),
            EstiloTabla.Columna(nameof(Vehiculo.Anio), "Año", 50, derecha: true),
            EstiloTabla.Columna(nameof(Vehiculo.Color), "Color", 65),
            EstiloTabla.Columna(nameof(Vehiculo.Precio), "Precio", 85, derecha: true),
            EstiloTabla.Columna(nameof(Vehiculo.Estado), "Estado", 105));
        _tabla.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex >= 0 && _tabla.Columns[e.ColumnIndex].Name == nameof(Vehiculo.Precio) && e.Value is decimal d)
            {
                e.Value = Formato.Dinero(d);
                e.FormattingApplied = true;
            }
        };
        EstiloTabla.PintarInsignias(_tabla, nameof(Vehiculo.Estado), Formato.InsigniaVehiculo);

        _estadoLista = new PanelEstado();
        var zonaTabla = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie };
        zonaTabla.Controls.Add(_estadoLista);
        zonaTabla.Controls.Add(_tabla);

        var tituloLista = Tema.Etiquetar("Catálogo", Tema.Subtitulo, Tema.Texto);
        tituloLista.Dock = DockStyle.Top;
        tituloLista.Padding = new Padding(0, 0, 0, 10);

        var tarjetaLista = new Tarjeta { Dock = DockStyle.Fill };
        tarjetaLista.Controls.Add(zonaTabla);
        tarjetaLista.Controls.Add(barra);
        tarjetaLista.Controls.Add(tituloLista);

        // ===== Formulario =====
        var anioMax = Reglas.AnioMaximo;
        _marca = new CampoFormulario("marca", "Marca", "Entre 2 y 40 caracteres. Ej.: Kia", 40);
        _modelo = new CampoFormulario("modelo", "Modelo", "Ej.: Rio, CX-5", 40);
        _placa = new CampoFormulario("placa", "Placa", "Formato AAA-9999. El guion se agrega solo.", Reglas.LargoPlaca);
        _chasis = new CampoFormulario("chasis", "Chasis (VIN)", "17 letras o números; se escribe en mayúsculas.", Reglas.LargoChasis);
        _anio = new CampoFormulario("anio", "Año", $"Entre {Reglas.AnioMinimo} y {anioMax}.", 4);
        _color = new CampoFormulario("color", "Color", "Solo letras. Ej.: Azul", 30);
        _precio = new CampoFormulario("precio", "Precio (USD)", "Mayor que 0, hasta 2 decimales. Ej.: 15000.50", 11);
        _campos = new[] { _marca, _modelo, _placa, _chasis, _anio, _color, _precio };

        FiltrosEntrada.Aplicar(_marca.Caja, t => Reglas.NormalizarMarcaModelo(t, 40), FiltrosEntrada.EsMarcaModelo);
        FiltrosEntrada.Aplicar(_modelo.Caja, t => Reglas.NormalizarMarcaModelo(t, 40), FiltrosEntrada.EsMarcaModelo);
        FiltrosEntrada.Aplicar(_placa.Caja, Reglas.NormalizarPlaca, FiltrosEntrada.EsPlaca);
        FiltrosEntrada.Aplicar(_chasis.Caja, Reglas.NormalizarChasis, FiltrosEntrada.EsAlfanumerico);
        FiltrosEntrada.Aplicar(_anio.Caja, t => Reglas.NormalizarDigitos(t, 4), FiltrosEntrada.EsDigito);
        FiltrosEntrada.Aplicar(_color.Caja, t => Reglas.NormalizarLetras(t, 30), FiltrosEntrada.EsLetra);
        FiltrosEntrada.Aplicar(_precio.Caja, Reglas.NormalizarPrecio, FiltrosEntrada.EsPrecio);

        // Validación inmediata al salir de cada campo (retroalimentación sin esperar al envío).
        _marca.Caja.Leave += (_, _) => ValidarSiTieneTexto(_marca, Reglas.Marca);
        _modelo.Caja.Leave += (_, _) => ValidarSiTieneTexto(_modelo, Reglas.Modelo);
        _placa.Caja.Leave += (_, _) => ValidarSiTieneTexto(_placa, Reglas.Placa);
        _chasis.Caja.Leave += (_, _) => ValidarSiTieneTexto(_chasis, Reglas.Chasis);
        _anio.Caja.Leave += (_, _) => ValidarSiTieneTexto(_anio, v => Reglas.Anio(v, out _));
        _color.Caja.Leave += (_, _) => ValidarSiTieneTexto(_color, Reglas.Color);
        _precio.Caja.Leave += (_, _) => ValidarSiTieneTexto(_precio, v => Reglas.Precio(v, out _));

        _banner = new BannerMensaje();
        _confirmacion = new PanelConfirmacion();
        _notaPermiso = Tema.Etiquetar("", Tema.Pequena, Tema.AdvertenciaTexto);
        _notaPermiso.Visible = false;
        _notaPermiso.Margin = new Padding(0, 0, 0, 10);

        _guardar = Tema.BotonPrimario("Guardar vehículo");
        _guardar.Margin = new Padding(0, 0, 8, 0);
        _guardar.Click += (_, _) => SolicitarGuardar();
        _limpiar = Tema.BotonSecundario("Limpiar");
        _limpiar.Click += (_, _) => SolicitarLimpiar();

        var botones = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Tema.Superficie, Margin = new Padding(0, 6, 0, 0) };
        botones.Controls.Add(_guardar);
        botones.Controls.Add(_limpiar);

        var tituloForm = Tema.Etiquetar("Nuevo vehículo", Tema.Subtitulo, Tema.Texto);
        tituloForm.Margin = new Padding(0);
        var subForm = Tema.Etiquetar("Los campos con * son obligatorios. Se registra como DISPONIBLE.", Tema.Pequena, Tema.TextoSecundario);
        subForm.MaximumSize = new Size(330, 0);
        subForm.Margin = new Padding(0, 2, 0, 14);

        var pilaForm = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Tema.Superficie
        };
        pilaForm.Controls.AddRange(new Control[] { tituloForm, subForm, _notaPermiso, _confirmacion, _banner });
        pilaForm.Controls.AddRange(_campos);
        pilaForm.Controls.Add(botones);
        pilaForm.SizeChanged += (_, _) => AjustarAncho(pilaForm);

        var tarjetaForm = new Tarjeta { Dock = DockStyle.Fill };
        tarjetaForm.Controls.Add(pilaForm);

        // ===== Distribución =====
        var rejilla = CrearRejillaAdaptable(tarjetaLista, tarjetaForm);

        Controls.Add(rejilla);
        Controls.Add(CrearEncabezado());
    }

    private void AjustarAncho(FlowLayoutPanel pila)
    {
        var ancho = pila.ClientSize.Width - (pila.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0) - 4;
        foreach (Control c in pila.Controls)
            if (c is CampoFormulario or BannerMensaje or PanelConfirmacion)
                c.Width = Math.Max(200, ancho);
        _notaPermiso.MaximumSize = new Size(Math.Max(200, ancho), 0);
    }

    public override void AplicarPermisos()
    {
        var puede = Ctx.Sesion.PuedeRegistrar;
        foreach (var c in _campos) c.Habilitar(puede);
        _guardar.Enabled = puede && !_guardando;
        _limpiar.Enabled = puede;
        _notaPermiso.Text = $"🔒 Su rol ({Ctx.Sesion.RolPrincipal}) solo permite consultar. Registrar vehículos requiere OPERADOR o ADMIN.";
        _notaPermiso.Visible = !puede;
    }

    // ---------- Listado ----------

    public override async Task RecargarAsync() => await CargarAsync(_filtroAplicado, seleccionarId: null);

    private async Task BuscarAsync()
    {
        var marca = _filtro.Text.Trim();
        _filtroAplicado = marca.Length == 0 ? null : marca;
        await CargarAsync(_filtroAplicado, null);
    }

    private async Task QuitarFiltroAsync()
    {
        _filtro.Clear();
        _filtroAplicado = null;
        await CargarAsync(null, null);
    }

    private async Task CargarAsync(string? marca, int? seleccionarId)
    {
        var ct = NuevaCarga();
        _estadoLista.MostrarCargando(marca is null ? "Cargando vehículos" : $"Buscando vehículos de «{marca}»");
        _actualizar.Enabled = _buscar.Enabled = false;
        _contador.Text = "";

        var r = await Ctx.Vehiculos.ListarAsync(marca, ct);
        if (ct.IsCancellationRequested || r.FueCancelado) return; // llegó otra búsqueda más reciente

        _actualizar.Enabled = _buscar.Enabled = true;
        _quitarFiltro.Enabled = marca is not null;

        if (!r.Exito)
        {
            _tabla.DataSource = null;
            _estadoLista.MostrarError(r.Error!, () => _ = CargarAsync(marca, seleccionarId));
            InformarEstado($"Error al listar vehículos ({r.Error!.DetalleTecnicoCorto()})");
            return;
        }

        var lista = r.Valor!;
        if (marca is null) _catalogo = lista;
        _tabla.DataSource = lista;
        _contador.Text = $"{lista.Count} vehículo{(lista.Count == 1 ? "" : "s")}{(marca is null ? "" : $" de «{marca}»")} · actualizado {Formato.Hora(DateTime.Now)}";

        if (lista.Count == 0)
        {
            if (marca is null)
                _estadoLista.MostrarVacio("Aún no hay vehículos", "Registre el primero con el formulario de la derecha.");
            else
                _estadoLista.MostrarVacio($"Sin resultados para «{marca}»", "Revise la marca escrita o quite el filtro para ver todo el catálogo.",
                    "Quitar filtro", () => _ = QuitarFiltroAsync());
        }
        else
        {
            _estadoLista.Ocultar();
            if (seleccionarId is int id) Seleccionar(id);
        }
        InformarEstado($"GET /api/vehiculos{(marca is null ? "" : "?marca=" + marca)} → HTTP {r.Status} · {lista.Count} registros");
    }

    private void Seleccionar(int idVehiculo)
    {
        foreach (DataGridViewRow fila in _tabla.Rows)
        {
            if (fila.DataBoundItem is Vehiculo v && v.IdVehiculo == idVehiculo)
            {
                fila.Selected = true;
                _tabla.CurrentCell = fila.Cells[0];
                _tabla.FirstDisplayedScrollingRowIndex = Math.Max(0, fila.Index - 2);
                return;
            }
        }
    }

    // ---------- Registro ----------

    private static void ValidarSiTieneTexto(CampoFormulario c, Func<string, string?> regla)
    {
        if (c.Texto.Length > 0) c.MostrarError(regla(c.Texto));
    }

    private void SolicitarGuardar()
    {
        if (_guardando) return;
        _banner.Ocultar();

        _marca.MostrarError(Reglas.Marca(_marca.Texto));
        _modelo.MostrarError(Reglas.Modelo(_modelo.Texto));
        _placa.MostrarError(Reglas.Placa(_placa.Texto));
        _chasis.MostrarError(Reglas.Chasis(_chasis.Texto));
        _anio.MostrarError(Reglas.Anio(_anio.Texto, out var anio));
        _color.MostrarError(Reglas.Color(_color.Texto));
        _precio.MostrarError(Reglas.Precio(_precio.Texto, out var precio));

        var primero = _campos.FirstOrDefault(c => c.TieneError);
        if (primero is not null)
        {
            _banner.ErrorTexto($"Corrija {_campos.Count(c => c.TieneError)} campo(s) marcado(s) antes de guardar.");
            primero.Caja.Focus();
            return;
        }

        var nuevo = new VehiculoNuevo
        {
            Marca = _marca.Texto,
            Modelo = _modelo.Texto,
            Placa = _placa.Texto,
            Chasis = _chasis.Texto,
            Anio = anio,
            Color = _color.Texto,
            Precio = precio
        };

        _confirmacion.Preguntar(
            $"¿Registrar {nuevo.Marca} {nuevo.Modelo} {nuevo.Anio}, placa {nuevo.Placa}, por {Formato.Dinero(nuevo.Precio)}?",
            "Sí, registrar",
            () => GuardarAsync(nuevo));
    }

    private async Task GuardarAsync(VehiculoNuevo nuevo)
    {
        if (_guardando) return; // evita el doble envío
        _guardando = true;
        _guardar.Enabled = false;
        _guardar.Text = "Guardando…";
        UseWaitCursor = true;

        try
        {
            var r = await Ctx.Vehiculos.CrearAsync(nuevo);
            if (r.Exito)
            {
                var v = r.Valor!;
                _banner.Exito($"Vehículo #{v.IdVehiculo} registrado (HTTP {r.Status}). {v.Marca} {v.Modelo}, placa {v.Placa}, estado {v.Estado}.");
                foreach (var c in _campos) { c.Texto = ""; c.MostrarError(null); }
                InformarEstado($"POST /api/vehiculos → HTTP {r.Status} · idVehiculo {v.IdVehiculo}");
                _filtro.Clear();
                _filtroAplicado = null;
                await CargarAsync(null, v.IdVehiculo);
                _marca.Caja.Focus();
                return;
            }

            MostrarErrorGuardado(r.Error!);
            InformarEstado($"POST /api/vehiculos → {r.Error!.DetalleTecnicoCorto()}");
        }
        finally
        {
            _guardando = false;
            _guardar.Text = "Guardar vehículo";
            _guardar.Enabled = Ctx.Sesion.PuedeRegistrar || !Ctx.Sesion.Activa;
            UseWaitCursor = false;
        }
    }

    private void MostrarErrorGuardado(ErrorApi e)
    {
        switch (e.Tipo)
        {
            case TipoError.Validacion:
                foreach (var (campo, mensaje) in e.ErroresCampo)
                    _campos.FirstOrDefault(c => c.Nombre.Equals(campo, StringComparison.OrdinalIgnoreCase))
                        ?.MostrarError($"El servidor rechazó este valor: {mensaje}");
                _banner.Error(e);
                _campos.FirstOrDefault(c => c.TieneError)?.Caja.Focus();
                break;

            case TipoError.Conflicto:
                // El servidor no siempre indica qué campo choca: se busca en el catálogo cargado.
                var detalle = (e.DetalleServidor ?? "").ToLowerInvariant();
                var conPlaca = _catalogo.FirstOrDefault(v => v.Placa.Equals(_placa.Texto, StringComparison.OrdinalIgnoreCase));
                var conChasis = _catalogo.FirstOrDefault(v => v.Chasis.Equals(_chasis.Texto, StringComparison.OrdinalIgnoreCase));
                if (conPlaca is not null) _placa.MostrarError($"Ya existe el vehículo #{conPlaca.IdVehiculo} con esta placa. Escriba otra.");
                else if (detalle.Contains("placa")) _placa.MostrarError("Ya existe un vehículo con esta placa.");
                if (conChasis is not null) _chasis.MostrarError($"Ya existe el vehículo #{conChasis.IdVehiculo} con este chasis. Revise el número.");
                else if (detalle.Contains("chasis")) _chasis.MostrarError("Ya existe un vehículo con este chasis.");
                if (!_placa.TieneError && !_chasis.TieneError)
                {
                    _placa.MostrarError("Puede estar repetida.");
                    _chasis.MostrarError("Puede estar repetido.");
                }
                _banner.Error(e);
                (_placa.TieneError ? _placa : _chasis).Caja.Focus();
                break;

            default:
                // 401 (además se pide iniciar sesión), 403, 5xx, sin conexión o tiempo agotado.
                // Los datos escritos se conservan para reintentar.
                _banner.Error(e, () => SolicitarGuardar());
                break;
        }
    }

    private void SolicitarLimpiar()
    {
        if (!TieneCambiosSinGuardar)
        {
            foreach (var c in _campos) c.MostrarError(null);
            _banner.Ocultar();
            return;
        }
        _confirmacion.Preguntar("¿Desea limpiar todos los campos? Se perderá lo escrito.", "Sí, limpiar", () =>
        {
            foreach (var c in _campos) { c.Texto = ""; c.MostrarError(null); }
            _banner.Ocultar();
            _marca.Caja.Focus();
        });
    }
}
