using Ape04.WinForms.App.UI;

namespace Ape04.WinForms.App.Vistas;

/// <summary>
/// Base de cada sección. Mantiene su estado al cambiar de sección o al volver a
/// iniciar sesión (los datos escritos no se pierden). Cancela la carga anterior
/// antes de iniciar otra para evitar condiciones de carrera.
/// </summary>
public abstract class VistaBase : UserControl
{
    private CancellationTokenSource? _carga;

    protected Contexto Ctx { get; }

    public abstract string Titulo { get; }
    public abstract string Descripcion { get; }

    public virtual bool TieneCambiosSinGuardar => false;

    /// <summary>Texto para la barra de estado (última acción).</summary>
    public event EventHandler<string>? EstadoCambiado;

    protected VistaBase(Contexto ctx)
    {
        Ctx = ctx;
        Dock = DockStyle.Fill;
        BackColor = Tema.Fondo;
        Font = Tema.Normal;
    }

    public abstract Task RecargarAsync();

    /// <summary>Habilita o deshabilita controles según el rol (ayuda de UX; el backend decide).</summary>
    public virtual void AplicarPermisos() { }

    /// <summary>Se llama la primera vez que se muestra la sección.</summary>
    public virtual Task AlMostrarPrimeraVezAsync() => RecargarAsync();

    protected CancellationToken NuevaCarga()
    {
        _carga?.Cancel();
        _carga?.Dispose();
        _carga = new CancellationTokenSource();
        return _carga.Token;
    }

    protected void InformarEstado(string texto) => EstadoCambiado?.Invoke(this, texto);

    protected Control CrearEncabezado()
    {
        var titulo = Tema.Etiquetar(Titulo, Tema.Titulo, Tema.Texto);
        titulo.Margin = new Padding(0);
        var descripcion = Tema.Etiquetar(Descripcion, Tema.Normal, Tema.TextoSecundario);
        descripcion.Margin = new Padding(0, 2, 0, 0);

        var pila = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            BackColor = Tema.Fondo,
            Padding = new Padding(0, 0, 0, 16)
        };
        pila.Controls.Add(titulo);
        pila.Controls.Add(descripcion);
        return pila;
    }

    protected static FlowLayoutPanel CrearBarra() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        BackColor = Tema.Superficie,
        Padding = new Padding(0, 0, 0, 12)
    };

    /// <summary>Caja de texto con borde para barras de herramientas (filtros).</summary>
    protected static (Panel Contenedor, TextBox Caja) CrearCajaBusqueda(string marcador, int ancho, string nombreAccesible)
    {
        var caja = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = Tema.Normal,
            PlaceholderText = marcador,
            Dock = DockStyle.Fill,
            AccessibleName = nombreAccesible
        };
        var interior = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Superficie, Padding = new Padding(10, 10, 10, 6) };
        interior.Controls.Add(caja);
        var borde = new Panel { Width = ancho, Height = Tema.AltoBoton, Padding = new Padding(1), BackColor = Tema.BordeFuerte, Margin = new Padding(0, 0, 8, 0) };
        borde.Controls.Add(interior);
        caja.Enter += (_, _) => borde.BackColor = Tema.Acento;
        caja.Leave += (_, _) => borde.BackColor = Tema.BordeFuerte;
        return (borde, caja);
    }

    protected static Label CrearContador() => new()
    {
        AutoSize = true,
        Font = Tema.Pequena,
        ForeColor = Tema.TextoSecundario,
        Margin = new Padding(8, 12, 0, 0)
    };

    /// <summary>
    /// Rejilla adaptable de dos zonas (lista y formulario):
    /// - Ancha: lado a lado; el formulario ocupa ~34 % (entre 340 y 460 px).
    /// - Angosta (menos de 820 px): una debajo de otra, la lista arriba.
    /// </summary>
    protected TableLayoutPanel CrearRejillaAdaptable(Control lista, Control formulario)
    {
        var r = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Fondo, ColumnCount = 2, RowCount = 2 };
        r.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        r.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, S(400)));
        r.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        r.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        r.Controls.Add(lista, 0, 0);
        r.Controls.Add(formulario, 1, 0);

        bool? angostoPrevio = null;
        r.Resize += (_, _) =>
        {
            var angosto = r.Width < S(820);
            r.SuspendLayout();
            if (angosto)
            {
                r.ColumnStyles[1].Width = 0;
                r.RowStyles[0] = new RowStyle(SizeType.Percent, 55);
                r.RowStyles[1] = new RowStyle(SizeType.Percent, 45);
                if (angostoPrevio != true)
                {
                    r.SetCellPosition(formulario, new TableLayoutPanelCellPosition(0, 1));
                    lista.Margin = new Padding(0, 0, 0, S(12));
                }
            }
            else
            {
                r.ColumnStyles[1].Width = Math.Clamp((int)(r.Width * 0.34), S(340), S(460));
                r.RowStyles[0] = new RowStyle(SizeType.Percent, 100);
                r.RowStyles[1] = new RowStyle(SizeType.Absolute, 0);
                if (angostoPrevio != false)
                {
                    r.SetCellPosition(formulario, new TableLayoutPanelCellPosition(1, 0));
                    lista.Margin = new Padding(0, 0, S(16), 0);
                }
            }
            angostoPrevio = angosto;
            r.ResumeLayout(true);
        };
        return r;
    }

    /// <summary>Escala un valor de 96 ppp a la densidad real de la pantalla.</summary>
    protected int S(int valor) => (int)Math.Round(valor * DeviceDpi / 96f);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _carga?.Cancel();
            _carga?.Dispose();
        }
        base.Dispose(disposing);
    }
}
