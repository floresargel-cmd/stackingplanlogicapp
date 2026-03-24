using StackPlan.Application.Abstraction;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    public sealed class GridUtilityService : IGridUtilityService
    {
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
