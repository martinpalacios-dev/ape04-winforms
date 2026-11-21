using Ape04.WinForms.App.Vistas;

namespace Ape04.WinForms.App.Formularios;

/// <summary>Entrada del menú lateral: cada sección se registra en su propio archivo parcial de MainForm.</summary>
public sealed record Seccion(string Icono, string Titulo, string Ayuda, Func<VistaBase> Crear);
