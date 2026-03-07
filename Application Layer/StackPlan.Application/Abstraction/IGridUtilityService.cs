using System.Windows.Forms;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Provides utility services for managing DataGridView controls.
    /// </summary>
    public interface IGridUtilityService
    {
        /// <summary>
        /// Clears the contents of one or more DataGridView controls.
        /// </summary>
        /// <param name="grids">A variable number of DataGridView controls to be cleared.</param>
        void ClearGrids(params DataGridView[] grids);
    }
}
