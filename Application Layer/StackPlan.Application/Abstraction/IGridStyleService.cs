using System.Windows.Forms;

namespace StackPlan.Application.Abstraction
{
    /// <summary>
    /// Defines a contract for applying default styling to <see cref="DataGridView"/> controls.
    /// Implementations of this interface should encapsulate the logic required to
    /// standardize the appearance and formatting of grid controls across the application.
    /// </summary>
    public interface IGridStyleService
    {
        /// <summary>
        /// Applies the default style settings to the specified <see cref="DataGridView"/>.
        /// This may include cell formatting, header styling, color schemes, and other
        /// visual adjustments to ensure consistency throughout the application's UI.
        /// </summary>
        /// <param name="grid">The <see cref="DataGridView"/> control to style.</param>
        void ApplyDefaultStyle(DataGridView grid);
    }
}
