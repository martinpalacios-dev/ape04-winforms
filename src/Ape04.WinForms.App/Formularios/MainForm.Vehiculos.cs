using Ape04.WinForms.App.Vistas;

namespace Ape04.WinForms.App.Formularios;

public sealed partial class MainForm
{
    partial void RegistrarVehiculos() =>
        AgregarSeccion(new Seccion("🚘", "Vehículos", "Registrar y consultar el catálogo", () => new VehiculosView(_ctx)));
}
