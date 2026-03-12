using System.Windows.Forms;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a service contract for applying visual styles to DataGridView controls.
    /// </summary>
    public interface IGridStyleService
    {
        /// <summary>
        /// Applies the default visual style configuration to the specified DataGridView control.
        /// </summary>
        /// <param name="grid">The DataGridView control to apply styling to.</param>
        void ApplyDefaultStyle(DataGridView grid);
    }
}
