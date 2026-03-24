using StackPlan.Application.Abstraction;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace StackPlan.Application.Services
{
    public sealed class GridStyleService : IGridStyleService
    {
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
    }
}
