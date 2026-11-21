using Ape04.WinForms.Api.Http;
using Ape04.WinForms.Api.Modelos;
using Ape04.WinForms.Api.Validacion;
using Ape04.WinForms.App.UI;

namespace Ape04.WinForms.App.Vistas;

/// <summary>
/// Compradores: listado paginado (GET /api/compradores?limit=&amp;offset=) y registro
/// (POST /api/compradores). Pruebas P04 y P05.
/// </summary>
public sealed class CompradoresView : VistaBase
{
    private const int TamanoPagina = 20;

    private readonly DataGridView _tabla;
    private readonly PanelEstado _estadoLista;
    private readonly Button _anterior;
    private readonly Button _siguiente;
    private readonly Button _actualizar;
    private readonly Label _rango;

    private readonly CampoFormulario _documento, _nombre, _correo;
    private readonly CampoFormulario[] _campos;
    private readonly BannerMensaje _banner;
    private readonly PanelConfirmacion _confirmacion;
    private readonly Button _guardar;
    private readonly Button _limpiar;
    private readonly Label _notaPermiso;

    private int _offset;
    private int _total;
    private bool _guardando;

    public override string Titulo => "Compradores";
    public override string Descripcion => "Catálogo compartido de compradores servido por FastAPI a través de NGINX.";
    public override bool TieneCambiosSinGuardar => _campos.Any(c => c.Texto.Length > 0);

    public CompradoresView(Contexto ctx) : base(ctx)
    {
        // ===== Lista =====
        _anterior = Tema.BotonSecundario("‹  Anterior");
        _anterior.Margin = new Padding(0, 0, 8, 0);
        _anterior.Click += async (_, _) => await CargarAsync(Math.Max(0, _offset - TamanoPagina), null);
        _siguiente = Tema.BotonSecundario("Siguiente  ›");
        _siguiente.Margin = new Padding(0, 0, 8, 0);
        _siguiente.Click += async (_, _) => await CargarAsync(_offset + TamanoPagina, null);
        _actualizar = Tema.BotonSecundario("⟳  Actualizar (F5)");
        _actualizar.Margin = new Padding(0, 0, 8, 0);
        _actualizar.Click += async (_, _) => await RecargarAsync();
        _rango = CrearContador();
        _anterior.Enabled = _siguiente.Enabled = false;

        var barra = CrearBarra();
        barra.Controls.AddRange(new Control[] { _anterior, _siguiente, _actualizar, _rango });

        _tabla = EstiloTabla.Crear();
        _tabla.AccessibleName = "Tabla de compradores";
        _tabla.Columns.AddRange(
            EstiloTabla.Columna(nameof(Comprador.Id), "ID", 40, derecha: true),
            EstiloTabla.Columna(nameof(Comprador.Documento), "Documento", 90),
            EstiloTabla.Columna(nameof(Comprador.Nombre), "Nombre", 140),
            EstiloTabla.Columna(nameof(Comprador.Correo), "Correo", 160));

        _estadoLista = new PanelEstado();
        var zonaTabla = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie };
        zonaTabla.Controls.Add(_estadoLista);
        zonaTabla.Controls.Add(_tabla);

        var tituloLista = Tema.Etiquetar("Listado", Tema.Subtitulo, Tema.Texto);
        tituloLista.Dock = DockStyle.Top;
        tituloLista.Padding = new Padding(0, 0, 0, 10);

        var tarjetaLista = new Tarjeta { Dock = DockStyle.Fill };
        tarjetaLista.Controls.Add(zonaTabla);
        tarjetaLista.Controls.Add(barra);
        tarjetaLista.Controls.Add(tituloLista);

        // ===== Formulario =====
        _documento = new CampoFormulario("documento", "Documento", "10 números (cédula). Debe ser único.", Reglas.LargoDocumento);
        _nombre = new CampoFormulario("nombre", "Nombre completo", "Al menos 3 letras. Solo letras y espacios.", 100);
        _correo = new CampoFormulario("correo", "Correo", "Ej.: nombre@dominio.com", 120);
        _campos = new[] { _documento, _nombre, _correo };

        FiltrosEntrada.Aplicar(_documento.Caja, t => Reglas.NormalizarDigitos(t, Reglas.LargoDocumento), FiltrosEntrada.EsDigito);
        FiltrosEntrada.Aplicar(_nombre.Caja, t => Reglas.NormalizarLetras(t, 100), FiltrosEntrada.EsLetra);
        FiltrosEntrada.Aplicar(_correo.Caja, Reglas.NormalizarCorreo, FiltrosEntrada.EsCorreo);

        _documento.Caja.Leave += (_, _) => { if (_documento.Texto.Length > 0) _documento.MostrarError(Reglas.Documento(_documento.Texto)); };
        _nombre.Caja.Leave += (_, _) => { if (_nombre.Texto.Length > 0) _nombre.MostrarError(Reglas.Nombre(_nombre.Texto)); };
        _correo.Caja.Leave += (_, _) => { if (_correo.Texto.Length > 0) _correo.MostrarError(Reglas.Correo(_correo.Texto)); };

        _banner = new BannerMensaje();
        _confirmacion = new PanelConfirmacion();
        _notaPermiso = Tema.Etiquetar("", Tema.Pequena, Tema.AdvertenciaTexto);
        _notaPermiso.Visible = false;
        _notaPermiso.Margin = new Padding(0, 0, 0, 10);

        _guardar = Tema.BotonPrimario("Guardar comprador");
        _guardar.Margin = new Padding(0, 0, 8, 0);
        _guardar.Click += (_, _) => SolicitarGuardar();
        _limpiar = Tema.BotonSecundario("Limpiar");
        _limpiar.Click += (_, _) => SolicitarLimpiar();

        var botones = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Tema.Superficie, Margin = new Padding(0, 6, 0, 0) };
        botones.Controls.Add(_guardar);
        botones.Controls.Add(_limpiar);

        var tituloForm = Tema.Etiquetar("Nuevo comprador", Tema.Subtitulo, Tema.Texto);
        tituloForm.Margin = new Padding(0);
        var subForm = Tema.Etiquetar("Los campos con * son obligatorios.", Tema.Pequena, Tema.TextoSecundario);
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
        pilaForm.SizeChanged += (_, _) =>
        {
            var ancho = Math.Max(200, pilaForm.ClientSize.Width - 4);
            foreach (Control c in pilaForm.Controls)
                if (c is CampoFormulario or BannerMensaje or PanelConfirmacion) c.Width = ancho;
            _notaPermiso.MaximumSize = new Size(ancho, 0);
        };

        var tarjetaForm = new Tarjeta { Dock = DockStyle.Fill };
        tarjetaForm.Controls.Add(pilaForm);

        var rejilla = CrearRejillaAdaptable(tarjetaLista, tarjetaForm);

        Controls.Add(rejilla);
        Controls.Add(CrearEncabezado());
    }

    public override void AplicarPermisos()
    {
        var puede = Ctx.Sesion.PuedeRegistrar;
        foreach (var c in _campos) c.Habilitar(puede);
        _guardar.Enabled = puede && !_guardando;
        _limpiar.Enabled = puede;
        _notaPermiso.Text = $"🔒 Su rol ({Ctx.Sesion.RolPrincipal}) solo permite consultar. Registrar compradores requiere OPERADOR o ADMIN.";
        _notaPermiso.Visible = !puede;
    }

    // ---------- Listado ----------

    public override Task RecargarAsync() => CargarAsync(_offset, null);

    private async Task CargarAsync(int offset, int? seleccionarId)
    {
        var ct = NuevaCarga();
        _estadoLista.MostrarCargando("Cargando compradores");
        _anterior.Enabled = _siguiente.Enabled = _actualizar.Enabled = false;

        var r = await Ctx.Compradores.ListarAsync(TamanoPagina, offset, ct);
        if (ct.IsCancellationRequested || r.FueCancelado) return;

        _actualizar.Enabled = true;
        if (!r.Exito)
        {
            _tabla.DataSource = null;
            _rango.Text = "";
            _anterior.Enabled = _offset > 0;
            _siguiente.Enabled = _offset + TamanoPagina < _total;
            _estadoLista.MostrarError(r.Error!, () => _ = CargarAsync(offset, seleccionarId));
            InformarEstado($"Error al listar compradores ({r.Error!.DetalleTecnicoCorto()})");
            return;
        }

        var pagina = r.Valor!;
        _total = pagina.Total;

        // Si la página quedó fuera de rango (por ejemplo tras cambios), se vuelve a la última válida.
        if (pagina.Items.Count == 0 && _total > 0 && offset > 0)
        {
            await CargarAsync(Math.Max(0, (_total - 1) / TamanoPagina * TamanoPagina), seleccionarId);
            return;
        }

        _offset = offset;
        _tabla.DataSource = pagina.Items;
        var desde = pagina.Items.Count == 0 ? 0 : _offset + 1;
        var hasta = _offset + pagina.Items.Count;
        _rango.Text = $"Mostrando {desde}–{hasta} de {_total} · página {_offset / TamanoPagina + 1} de {Math.Max(1, (int)Math.Ceiling(_total / (double)TamanoPagina))} · actualizado {Formato.Hora(DateTime.Now)}";
        _anterior.Enabled = _offset > 0;
        _siguiente.Enabled = hasta < _total;

        if (pagina.Items.Count == 0)
            _estadoLista.MostrarVacio("Aún no hay compradores", "Registre el primero con el formulario de la derecha.");
        else
        {
            _estadoLista.Ocultar();
            if (seleccionarId is int id) Seleccionar(id);
        }
        InformarEstado($"GET /api/compradores?limit={TamanoPagina}&offset={_offset} → HTTP {r.Status} · total {_total}");
    }

    private void Seleccionar(int id)
    {
        foreach (DataGridViewRow fila in _tabla.Rows)
        {
            if (fila.DataBoundItem is Comprador c && c.Id == id)
            {
                fila.Selected = true;
                _tabla.CurrentCell = fila.Cells[0];
                _tabla.FirstDisplayedScrollingRowIndex = Math.Max(0, fila.Index - 2);
                return;
            }
        }
    }

    // ---------- Registro ----------

    private void SolicitarGuardar()
    {
        if (_guardando) return;
        _banner.Ocultar();

        _documento.MostrarError(Reglas.Documento(_documento.Texto));
        _nombre.MostrarError(Reglas.Nombre(_nombre.Texto));
        _correo.MostrarError(Reglas.Correo(_correo.Texto));

        var primero = _campos.FirstOrDefault(c => c.TieneError);
        if (primero is not null)
        {
            _banner.ErrorTexto($"Corrija {_campos.Count(c => c.TieneError)} campo(s) marcado(s) antes de guardar.");
            primero.Caja.Focus();
            return;
        }

        var nuevo = new CompradorNuevo
        {
            Documento = _documento.Texto,
            Nombre = _nombre.Texto,
            Correo = _correo.Texto
        };
        _confirmacion.Preguntar($"¿Registrar a {nuevo.Nombre} (documento {nuevo.Documento})?", "Sí, registrar", () => GuardarAsync(nuevo));
    }

    private async Task GuardarAsync(CompradorNuevo nuevo)
    {
        if (_guardando) return;
        _guardando = true;
        _guardar.Enabled = false;
        _guardar.Text = "Guardando…";
        UseWaitCursor = true;

        try
        {
            var r = await Ctx.Compradores.CrearAsync(nuevo);
            if (r.Exito)
            {
                var c = r.Valor!;
                _banner.Exito($"Comprador #{c.Id} registrado (HTTP {r.Status}): {c.Nombre}, {c.Correo}.");
                foreach (var campo in _campos) { campo.Texto = ""; campo.MostrarError(null); }
                InformarEstado($"POST /api/compradores → HTTP {r.Status} · id {c.Id}");
                // El nuevo comprador queda al final del listado: se muestra la última página.
                var ultimaPagina = _total / TamanoPagina * TamanoPagina;
                await CargarAsync(ultimaPagina, c.Id);
                _documento.Caja.Focus();
                return;
            }

            var e = r.Error!;
            switch (e.Tipo)
            {
                case TipoError.Conflicto:
                    _documento.MostrarError("Ya existe un comprador con este documento. Revise el número.");
                    _banner.Error(e);
                    _documento.Caja.Focus();
                    break;
                case TipoError.Validacion:
                    foreach (var (campo, mensaje) in e.ErroresCampo)
                        _campos.FirstOrDefault(x => x.Nombre.Equals(campo, StringComparison.OrdinalIgnoreCase))
                            ?.MostrarError(MensajePropio(campo) ?? $"El servidor rechazó este valor: {mensaje}");
                    _banner.Error(e);
                    break;
                default:
                    _banner.Error(e, () => SolicitarGuardar());
                    break;
            }
            InformarEstado($"POST /api/compradores → {e.DetalleTecnicoCorto()}");
        }
        finally
        {
            _guardando = false;
            _guardar.Text = "Guardar comprador";
            _guardar.Enabled = Ctx.Sesion.PuedeRegistrar || !Ctx.Sesion.Activa;
            UseWaitCursor = false;
        }
    }

    /// <summary>FastAPI responde la validación en inglés: se muestra un mensaje propio en español.</summary>
    private string? MensajePropio(string campo) => campo.ToLowerInvariant() switch
    {
        "documento" => Reglas.Documento(_documento.Texto) ?? "El servidor no aceptó el documento.",
        "nombre" => Reglas.Nombre(_nombre.Texto) ?? "El servidor no aceptó el nombre.",
        "correo" => Reglas.Correo(_correo.Texto) ?? "El servidor no aceptó el correo.",
        _ => null
    };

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
            _documento.Caja.Focus();
        });
    }
}
