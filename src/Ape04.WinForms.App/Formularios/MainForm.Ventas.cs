using Ape04.WinForms.App.Vistas;

namespace Ape04.WinForms.App.Formularios;

public sealed partial class MainForm
{
    partial void RegistrarVentas() =>
        AgregarSeccion(new Seccion("🧾", "Ventas", "Consultar ventas (solo lectura)", () => new VentasView(_ctx)));
}
