using Ape04.WinForms.App.UI;

namespace Ape04.WinForms.App.Formularios;

/// <summary>Guía breve y accesible (heurística 10: ayuda y documentación).</summary>
public sealed class AyudaForm : Form
{
    public AyudaForm()
    {
        Text = "Ayuda · AutoGestión";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(640, 600);
        BackColor = Tema.Superficie;
        Font = Tema.Normal;
        KeyPreview = true;

        var pila = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(28, 24, 28, 16),
            BackColor = Tema.Superficie
        };

        void Titulo(string t)
        {
            var l = Tema.Etiquetar(t, Tema.Subtitulo, Tema.Texto);
            l.Margin = new Padding(0, 12, 0, 6);
            pila.Controls.Add(l);
        }
        void Parrafo(string t)
        {
            var l = Tema.Etiquetar(t, Tema.Normal, Tema.GrisTexto);
            l.MaximumSize = new Size(570, 0);
            l.Margin = new Padding(0, 0, 0, 6);
            pila.Controls.Add(l);
        }

        var t0 = Tema.Etiquetar("Cómo usar AutoGestión", Tema.Titulo, Tema.Texto);
        pila.Controls.Add(t0);

        Titulo("Secciones");
        Parrafo("Vehículos: registre vehículos nuevos (quedan DISPONIBLES) y consulte el catálogo; puede filtrar por marca.");
        Parrafo("Compradores: registre compradores (documento de 10 números, único) y consulte el listado por páginas.");
        Parrafo("Ventas: consulte las ventas y su estado. Las ventas se registran únicamente desde la app móvil (PWA).");

        Titulo("Estados de un vehículo");
        Parrafo("● Disponible: se puede vender.   ◐ Reservado: una venta lo está procesando.   ■ Vendido: ya tiene una venta completada.");

        Titulo("Estados de una venta");
        foreach (var e in new[] { "COMPLETADA", "PENDIENTE", "EN_REVISION", "FALLIDA" })
            Parrafo($"{Formato.InsigniaVenta(e).Texto}: {Formato.DescripcionEstadoVenta(e)}");
        Parrafo("Notificación: «Enviada» indica que el aviso llegó al servicio de notificaciones. Solo aplica a ventas completadas.");

        Titulo("Atajos de teclado");
        Parrafo("Ctrl+1, Ctrl+2, Ctrl+3: cambiar de sección · F5: actualizar la lista · F1: esta ayuda · Esc: cancelar una confirmación · Enter: iniciar sesión.");

        Titulo("Sesión y errores");
        Parrafo("La sesión dura 30 minutos y no se renueva sola: a los 2 minutos del final verá un aviso. Si vence, vuelva a iniciar sesión; lo escrito se conserva.");
        Parrafo("Cada error muestra la causa y qué hacer. En «Ver detalles técnicos» encontrará el código HTTP y el código del servidor.");

        var cerrar = Tema.BotonPrimario("Entendido");
        cerrar.Click += (_, _) => Close();
        var pie = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 64, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16, 12, 16, 12), BackColor = Tema.Fondo };
        pie.Controls.Add(cerrar);

        Controls.Add(pila);
        Controls.Add(pie);
        AcceptButton = cerrar;
        CancelButton = cerrar;
    }
}
