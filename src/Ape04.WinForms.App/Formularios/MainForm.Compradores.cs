using Ape04.WinForms.App.Vistas;

namespace Ape04.WinForms.App.Formularios;

public sealed partial class MainForm
{
    partial void RegistrarCompradores() =>
        AgregarSeccion(new Seccion("👥", "Compradores", "Registrar y consultar compradores", () => new CompradoresView(_ctx)));
}
