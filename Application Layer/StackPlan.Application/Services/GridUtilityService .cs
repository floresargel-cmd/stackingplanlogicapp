using StackPlan.Application.Abstraction;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides utility methods for managing DataGridView controls.
    /// </summary>
    public sealed class GridUtilityService : IGridUtilityService
    {
        /// <summary>
        /// Clears the data, rows, and columns from one or more DataGridView controls.
        /// </summary>
        /// <param name="grids">A variable number of DataGridView controls to be cleared. Null or empty arrays are safely ignored.</param>
        /// <remarks>
        /// This method performs a complete cleanup of the specified grids by:
        /// <list type="bullet">
        /// <item><description>Setting the DataSource to null</description></item>
        /// <item><description>Clearing all rows</description></item>
        /// <item><description>Clearing all columns</description></item>
        /// <item><description>Refreshing the grid display</description></item>
        /// </list>
        /// Null entries within the grids array are safely skipped.
        /// </remarks>
        public void ClearGrids(params DataGridView[] grids) {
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

                grid.DataSource = null;
                grid.Rows.Clear();
                grid.Columns.Clear();
                grid.Refresh();
            }
        }
    }
}
