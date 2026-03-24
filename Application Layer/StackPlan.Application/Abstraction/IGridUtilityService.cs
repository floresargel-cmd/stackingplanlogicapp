using System.Windows.Forms;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides utility methods for working with <see cref="DataGridView"/> controls.
    /// </summary>
    public interface IGridUtilityService
    {
        /// <summary>
        /// Clears the contents of the specified <see cref="DataGridView"/> controls.
        /// </summary>
        /// <param name="grids">An array of <see cref="DataGridView"/> instances to be cleared.</param>
        void ClearGrids(params DataGridView[] grids);
    }
}
