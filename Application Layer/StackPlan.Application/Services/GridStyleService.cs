using StackPlan.Application.Abstraction;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides styling utilities for <see cref="DataGridView"/> controls.
    /// </summary>
    /// <remarks>
    /// This service applies a consistent visual style to grid controls used throughout the application,
    /// ensuring a uniform look and feel for headers, rows, and selection states.
    /// </remarks>
    public sealed class GridStyleService : IGridStyleService
    {
        /// <summary>
        /// Applies the default style settings to the specified <see cref="DataGridView"/>.
        /// </summary>
        /// <param name="grid">The <see cref="DataGridView"/> to style.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="grid"/> is <c>null</c>.</exception>
        /// <remarks>
        /// The default style includes:
        /// <list type="bullet">
        /// <item>SteelBlue header background with white, bold text</item>
        /// <item>White row background with light gray alternating rows</item>
        /// <item>Dark blue selection background with white selection text</item>
        /// <item>Automatic column sizing to fit cell content</item>
        /// </list>
        /// </remarks>
        public void ApplyDefaultStyle(DataGridView grid) {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            grid.EnableHeadersVisualStyles = false;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.SteelBlue;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            grid.RowsDefaultCellStyle.BackColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.LightGray;

            grid.DefaultCellStyle.SelectionBackColor = Color.DarkBlue;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;

            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }
    }
}
