using Ape04.WinForms.Api.Configuracion;
using Ape04.WinForms.Api.Http;
using Ape04.WinForms.Api.Sesion;
using Ape04.WinForms.App.Formularios;

namespace Ape04.WinForms.App;

internal static class Program
{
    /// <summary>
    /// Flujo: inicio de sesión → ventana principal. Al cerrar sesión se vuelve
    /// al inicio de sesión; al cerrar la ventana termina la aplicación.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show(
                "Ocurrió un error inesperado en la aplicación. Sus datos en el servidor no se modificaron.\n\nDetalle técnico: " + e.Exception.Message,
                "AutoGestión", MessageBoxButtons.OK, MessageBoxIcon.Error);

        var config = ApiConfig.Cargar();
        var sesion = new SesionUsuario();
        using var api = new ApiClient(config, sesion);
        var ctx = new Contexto(config, api, sesion);

        while (true)
        {
            using (var login = new LoginForm(ctx))
            {
                if (login.ShowDialog() != DialogResult.OK) break;
            }

            using var principal = new MainForm(ctx);
            Application.Run(principal);
            sesion.Cerrar();
            if (!principal.SolicitoCerrarSesion) break;
        }
    }
}
