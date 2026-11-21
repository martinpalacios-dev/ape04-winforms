using System.Drawing.Drawing2D;

namespace Ape04.WinForms.App.UI;

/// <summary>Estilo común de las tablas e insignias de estado pintadas en la celda.</summary>
public static class EstiloTabla
{
    public static DataGridView Crear()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToOrderColumns = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            BackgroundColor = Tema.Superficie,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Tema.Borde,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 40,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = Tema.Normal,
            StandardTab = true
        };
        g.RowTemplate.Height = 38;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Tema.Fondo,
            ForeColor = Tema.TextoSecundario,
            Font = Tema.Etiqueta,
            SelectionBackColor = Tema.Fondo,
            SelectionForeColor = Tema.TextoSecundario,
            Padding = new Padding(8, 0, 8, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Tema.Superficie,
            ForeColor = Tema.Texto,
            SelectionBackColor = Tema.AzulSuave,
            SelectionForeColor = Tema.Texto,
            Padding = new Padding(8, 0, 8, 0),
            Font = Tema.Normal
        };
        g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Tema.FilaAlterna };
        // Se selecciona la fila completa: el recuadro punteado de la celda activa no aporta nada.
        g.RowPrePaint += (_, e) => e.PaintParts &= ~DataGridViewPaintParts.Focus;
        Tema.DobleBufer(g);
        return g;
    }

    public static DataGridViewTextBoxColumn Columna(string propiedad, string titulo, float peso, bool derecha = false)
    {
        var c = new DataGridViewTextBoxColumn
        {
            DataPropertyName = propiedad,
            Name = propiedad,
            HeaderText = titulo,
            FillWeight = peso,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (derecha)
        {
            c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        return c;
    }

    /// <summary>Pinta la columna indicada como insignia: fondo suave, símbolo y texto.</summary>
    public static void PintarInsignias(DataGridView g, string columna, Func<string?, (string Texto, Color Fondo, Color Frente)> estilo)
    {
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex].Name != columna || e.Graphics is null) return;

            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            var (texto, fondo, frente) = estilo(e.Value?.ToString());
            var tam = TextRenderer.MeasureText(texto, Tema.Etiqueta);
            var alto = 24;
            var r = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + (e.CellBounds.Height - alto) / 2,
                Math.Min(tam.Width + 16, e.CellBounds.Width - 12), alto);

            // El suavizado se activa solo para la insignia y se restaura: si quedara activo,
            // las demás celdas se pintarían con bordes difusos (líneas verticales).
            var suavizadoPrevio = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = Tema.Redondeado(r, 12))
            using (var b = new SolidBrush(fondo))
                e.Graphics.FillPath(b, path);
            e.Graphics.SmoothingMode = suavizadoPrevio;
            TextRenderer.DrawText(e.Graphics, texto, Tema.Etiqueta, r, frente,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.Handled = true;
        };
    }
}
