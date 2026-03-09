using System.Windows.Forms;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for applying consistent styling to DataGridView controls.
    /// </summary>
    public interface IGridStyleService
    {
        /// <summary>
        /// Applies the default style configuration to a single DataGridView control.
        /// </summary>
        /// <param name="grid">The DataGridView control to style.</param>
        void ApplyDefaultStyle(DataGridView grid);

        /// <summary>
        /// Applies the default style configuration to multiple DataGridView controls.
        /// </summary>
        /// <param name="grids">One or more DataGridView controls to style.</param>
        void ApplyDefaultStyle(params DataGridView[] grids);
    }
}
