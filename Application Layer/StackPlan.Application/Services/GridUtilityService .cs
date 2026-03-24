using StackPlan.Application.Abstraction;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    /// <summary>
    /// Provides utility methods for managing and clearing multiple <see cref="DataGridView"/> controls.
    /// </summary>
    public sealed class GridUtilityService : IGridUtilityService
    {
        /// <summary>
        /// Clears the contents, columns, and data sources of the specified <see cref="DataGridView"/> controls.
        /// </summary>
        /// <param name="grids">
        /// An array of <see cref="DataGridView"/> instances to be cleared. 
        /// If the array is null or empty, the method returns without performing any action.
        /// Null entries within the array are ignored.
        /// </param>
        /// <remarks>
        /// This method sets the <c>DataSource</c> property to null, clears all rows and columns,
        /// and refreshes each grid to ensure the UI is updated.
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
