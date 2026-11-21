namespace Ape04.WinForms.App.UI;

/// <summary>
/// Confirmación en línea (sin ventanas emergentes): "¿Desea limpiar todos los campos?".
/// El foco inicial va a "Cancelar" para que Enter no confirme por accidente; Esc cancela.
/// </summary>
public sealed class PanelConfirmacion : UserControl
{
    private readonly Label _pregunta;
    private readonly Button _confirmar;
    private readonly Button _cancelar;
    private Func<Task>? _alConfirmar;

    public PanelConfirmacion()
    {
        Visible = false;
        Dock = DockStyle.Top;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Tema.AdvertenciaSuave;
        Padding = new Padding(14, 10, 14, 10);
        Margin = new Padding(0, 0, 0, 12);
        AccessibleRole = AccessibleRole.Dialog;

        _pregunta = Tema.Etiquetar("", Tema.Negrita, Tema.AdvertenciaTexto);
        _pregunta.Margin = new Padding(0, 0, 0, 8);

        _confirmar = Tema.BotonPrimario("Sí");
        _cancelar = Tema.BotonSecundario("Cancelar");
        _confirmar.Margin = new Padding(0, 0, 8, 0);
        _confirmar.Click += async (_, _) =>
        {
            var accion = _alConfirmar;
            Cerrar();
            if (accion is not null) await accion();
        };
        _cancelar.Click += (_, _) => Cerrar();

        var botones = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = true, BackColor = Color.Transparent };
        botones.Controls.Add(_confirmar);
        botones.Controls.Add(_cancelar);

        var pila = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };
        pila.Controls.Add(_pregunta);
        pila.Controls.Add(botones);
        pila.SizeChanged += (_, _) => _pregunta.MaximumSize = new Size(Math.Max(120, pila.ClientSize.Width - 8), 0);
        Controls.Add(pila);
    }

    public bool Abierta => Visible;

    public void Preguntar(string pregunta, string textoConfirmar, Func<Task> alConfirmar)
    {
        _pregunta.Text = "⚠ " + pregunta;
        _confirmar.Text = textoConfirmar;
        _alConfirmar = alConfirmar;
        AccessibleName = pregunta;
        Visible = true;
        _cancelar.Focus();
    }

    public void Preguntar(string pregunta, string textoConfirmar, Action alConfirmar) =>
        Preguntar(pregunta, textoConfirmar, () => { alConfirmar(); return Task.CompletedTask; });

    public void Cerrar()
    {
        Visible = false;
        _alConfirmar = null;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape && Visible)
        {
            Cerrar();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
