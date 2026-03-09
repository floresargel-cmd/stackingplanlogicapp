using StackPlan.Application.Abstraction;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides styling functionality for DataGridView controls by applying consistent visual themes.
    /// </summary>
    public sealed class GridStyleService : IGridStyleService
    {
        /// <summary>
        /// Applies a default visual style to a DataGridView control with steel blue headers, 
        /// alternating row colors, and custom selection colors.
        /// </summary>
        /// <param name="grid">The DataGridView control to apply styling to.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="grid"/> is null.</exception>
        /// <remarks>
        /// The applied style includes:
        /// <list type="bullet">
        /// <item><description>Steel blue column headers with white text and bold Segoe UI font</description></item>
        /// <item><description>White background for standard rows and light gray for alternating rows</description></item>
        /// <item><description>Dark blue selection background with white text</description></item>
        /// <item><description>Auto-sizing columns to fit cell content</description></item>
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

        /// <summary>
        /// Applies a default visual style to multiple DataGridView controls.
        /// </summary>
        /// <param name="grids">An array of DataGridView controls to apply styling to.</param>
        /// <remarks>
        /// This method iterates through all provided grids and applies the default style to each valid grid.
        /// Null grids within the array are skipped without throwing an exception.
        /// If the array itself is null or empty, the method returns without performing any action.
        /// </remarks>
        public void ApplyDefaultStyle(params DataGridView[] grids) {
            if (grids == null || grids.Length == 0)
            {
                return;
            }

            foreach (DataGridView grid in grids)
            {
                if (grid == null)
                {
                    continue;
                }

                ApplyDefaultStyle(grid);
            }
        }
    }
}
