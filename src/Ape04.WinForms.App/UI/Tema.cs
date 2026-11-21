using System.Drawing.Drawing2D;

namespace Ape04.WinForms.App.UI;

/// <summary>
/// Identidad visual común a los cuatro clientes (misma paleta, tipografía y estados).
/// Contraste mínimo 4.5:1 entre texto y fondo.
/// </summary>
public static class Tema
{
    public static readonly Color Primario = ColorTranslator.FromHtml("#1E3A8A");
    public static readonly Color PrimarioOscuro = ColorTranslator.FromHtml("#172E6E");
    public static readonly Color Acento = ColorTranslator.FromHtml("#2563EB");
    public static readonly Color Fondo = ColorTranslator.FromHtml("#F4F6FA");
    public static readonly Color Superficie = Color.White;
    public static readonly Color Texto = ColorTranslator.FromHtml("#1F2937");
    public static readonly Color TextoSecundario = ColorTranslator.FromHtml("#6B7280");
    public static readonly Color Borde = ColorTranslator.FromHtml("#E5E7EB");
    public static readonly Color BordeFuerte = ColorTranslator.FromHtml("#9CA3AF");
    public static readonly Color Exito = ColorTranslator.FromHtml("#16A34A");
    public static readonly Color Error = ColorTranslator.FromHtml("#DC2626");
    public static readonly Color Advertencia = ColorTranslator.FromHtml("#D97706");
    public static readonly Color Informacion = ColorTranslator.FromHtml("#0284C7");
    public static readonly Color FilaAlterna = ColorTranslator.FromHtml("#FAFBFD");

    // Fondos suaves + texto oscuro del mismo tono (insignias y avisos con buen contraste).
    public static readonly Color ExitoSuave = ColorTranslator.FromHtml("#DCFCE7");
    public static readonly Color ExitoTexto = ColorTranslator.FromHtml("#166534");
    public static readonly Color ErrorSuave = ColorTranslator.FromHtml("#FEE2E2");
    public static readonly Color ErrorTexto = ColorTranslator.FromHtml("#991B1B");
    public static readonly Color AdvertenciaSuave = ColorTranslator.FromHtml("#FEF3C7");
    public static readonly Color AdvertenciaTexto = ColorTranslator.FromHtml("#92400E");
    public static readonly Color InfoSuave = ColorTranslator.FromHtml("#E0F2FE");
    public static readonly Color InfoTexto = ColorTranslator.FromHtml("#075985");
    public static readonly Color AzulSuave = ColorTranslator.FromHtml("#DBEAFE");
    public static readonly Color AzulTexto = ColorTranslator.FromHtml("#1E40AF");
    public static readonly Color GrisSuave = ColorTranslator.FromHtml("#F3F4F6");
    public static readonly Color GrisTexto = ColorTranslator.FromHtml("#374151");

    private const string Familia = "Segoe UI";
    public static readonly Font Normal = new(Familia, 10f);
    public static readonly Font Pequena = new(Familia, 9f);
    public static readonly Font Etiqueta = new(Familia + " Semibold", 9.5f);
    public static readonly Font Negrita = new(Familia + " Semibold", 10f);
    public static readonly Font Subtitulo = new(Familia + " Semibold", 12f);
    public static readonly Font Titulo = new(Familia + " Semibold", 16f);
    public static readonly Font Marca = new(Familia + " Semibold", 20f);
    public static readonly Font Icono = new("Segoe UI Symbol", 22f);
    public static readonly Font Monoespaciada = new("Consolas", 9f);

    /// <summary>Altura mínima de los botones (ley de Fitts: objetivos grandes).</summary>
    public const int AltoBoton = 40;

    public static Button BotonPrimario(string texto) => CrearBoton(texto, Primario, Color.White, Primario, PrimarioOscuro);

    public static Button BotonSecundario(string texto) => CrearBoton(texto, Superficie, Texto, BordeFuerte, GrisSuave);

    public static Button BotonEnCabecera(string texto) =>
        CrearBoton(texto, Primario, Color.White, ColorTranslator.FromHtml("#93A5D6"), PrimarioOscuro);

    private static Button CrearBoton(string texto, Color fondo, Color frente, Color borde, Color hover)
    {
        var b = new Button
        {
            Text = texto,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowOnly,
            MinimumSize = new Size(96, AltoBoton),
            Padding = new Padding(12, 0, 12, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = fondo,
            ForeColor = frente,
            Font = Negrita,
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false,
            TextImageRelation = TextImageRelation.ImageBeforeText
        };
        b.FlatAppearance.BorderColor = borde;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.MouseOverBackColor = hover;
        b.FlatAppearance.MouseDownBackColor = hover;
        b.EnabledChanged += (_, _) =>
        {
            // Deshabilitado: gris claro con texto legible (no solo cambio de color: también cambia el cursor).
            b.BackColor = b.Enabled ? fondo : GrisSuave;
            b.ForeColor = b.Enabled ? frente : TextoSecundario;
            b.FlatAppearance.BorderColor = b.Enabled ? borde : Borde;
            b.Cursor = b.Enabled ? Cursors.Hand : Cursors.Default;
        };
        return b;
    }

    public static Label Etiquetar(string texto, Font fuente, Color color, bool autoSize = true) => new()
    {
        Text = texto,
        Font = fuente,
        ForeColor = color,
        AutoSize = autoSize,
        BackColor = Color.Transparent
    };

    public static GraphicsPath Redondeado(Rectangle r, int radio)
    {
        var d = radio * 2;
        var p = new GraphicsPath();
        if (radio <= 0 || r.Width < d || r.Height < d)
        {
            p.AddRectangle(r);
            return p;
        }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /// <summary>Activa el doble búfer en controles que parpadean al redibujar.</summary>
    public static void DobleBufer(Control c) =>
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(c, true);
}

/// <summary>Tarjeta blanca con esquinas redondeadas y borde fino.</summary>
public class Tarjeta : Panel
{
    public int Radio { get; set; } = 10;

    public Tarjeta()
    {
        BackColor = Tema.Superficie;
        Padding = new Padding(20);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Fondo);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = Tema.Redondeado(r, Radio);
        using var fondo = new SolidBrush(BackColor);
        using var borde = new Pen(Tema.Borde);
        e.Graphics.FillPath(fondo, path);
        e.Graphics.DrawPath(borde, path);
    }
}
