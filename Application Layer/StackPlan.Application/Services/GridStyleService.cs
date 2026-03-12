using StackPlan.Application.Abstraction;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides styling services for <see cref="DataGridView"/> controls in the application.
    /// This service applies consistent visual themes and formatting to grid components.
    /// </summary>
    public sealed class GridStyleService : IGridStyleService
    {
        /// <summary>
        /// Applies a standardized default style to the specified <see cref="DataGridView"/> control.
        /// </summary>
        /// <param name="grid">The <see cref="DataGridView"/> control to style.</param>
        /// <remarks>
        /// This method applies the following styling:
        /// <list type="bullet">
        /// <item><description>Column headers: Steel blue background with white bold text (Segoe UI, 9pt).</description></item>
        /// <item><description>Rows: White background with alternating light gray rows.</description></item>
        /// <item><description>Selection: Dark blue background with white text.</description></item>
        /// <item><description>Column sizing: Auto-sized to fit cell content.</description></item>
        /// </list>
        /// Visual styles for headers are disabled to allow custom styling.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="grid"/> is null.</exception>
        public void ApplyDefaultStyle(DataGridView grid) {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            // Disable visual styles to allow custom header styling
            grid.EnableHeadersVisualStyles = false;

            // Configure column header appearance
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.SteelBlue;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            // Configure row colors for visual distinction
            grid.RowsDefaultCellStyle.BackColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.LightGray;

            // Configure selection highlighting
            grid.DefaultCellStyle.SelectionBackColor = Color.DarkBlue;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;

            // Enable automatic column sizing
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        }
    }
}
