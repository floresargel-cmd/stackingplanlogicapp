using StackPlan.Application.Models;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StackPlan.Application.Helper
{
    /// <summary>
    /// Provides utility methods for interacting with WinForms controls and application-specific models.
    /// </summary>
    public static class Helper
    {
        /// <summary>
        /// Asynchronously loads a value retrieved by a lookup function into a target <see cref="TextBox"/>.
        /// Ensures thread-safe updates to the control, handling cross-thread invocation if necessary.
        /// </summary>
        /// <param name="lookup">A function that takes a SQL Server name and returns a value as a string.</param>
        /// <param name="sqlServerName">The SQL Server name to use for the lookup.</param>
        /// <param name="targetTextBox">The <see cref="TextBox"/> to update with the retrieved value.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="lookup"/> or <paramref name="targetTextBox"/> is null.</exception>
        public static Task LoadBasketValueToTextBoxAsync(
            Func<string, string> lookup,
            string sqlServerName,
            TextBox targetTextBox) {
            if (lookup == null)
            {
                throw new ArgumentNullException(nameof(lookup));
            }

            if (targetTextBox == null)
            {
                throw new ArgumentNullException(nameof(targetTextBox));
            }

            string value = lookup(sqlServerName) ?? string.Empty;

            if (targetTextBox.IsDisposed || targetTextBox.Disposing)
            {
                return Task.CompletedTask;
            }

            if (!targetTextBox.InvokeRequired)
            {
                targetTextBox.Text = value;
                return Task.CompletedTask;
            }

            TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();

            _ = targetTextBox.BeginInvoke(new Action(() =>
            {
                try
                {
                    if (!targetTextBox.IsDisposed && !targetTextBox.Disposing)
                    {
                        targetTextBox.Text = value;
                    }

                    tcs.SetResult(true);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            }));

            return tcs.Task;
        }

        /// <summary>
        /// Enables or disables all <see cref="TextBox"/> controls within the specified parent control, recursively.
        /// </summary>
        /// <param name="parent">The parent <see cref="Control"/> containing child controls.</param>
        /// <param name="enabled">True to enable text boxes; false to disable them.</param>
        public static void SetTextBoxesEnabled(Control parent, bool enabled) {
            foreach (Control control in parent.Controls)
            {
                if (control is TextBox textBox)
                {
                    textBox.Enabled = enabled;
                }

                if (control.HasChildren)
                {
                    SetTextBoxesEnabled(control, enabled);
                }
            }
        }

        /// <summary>
        /// Populates the provided <see cref="TextBox"/> controls with values from a <see cref="SawJobInfo"/> object,
        /// but only if the text boxes are currently empty.
        /// </summary>
        /// <param name="sawJobInfo">The <see cref="SawJobInfo"/> containing job data.</param>
        /// <param name="txtDie">The <see cref="TextBox"/> for the die value.</param>
        /// <param name="txtSoNum">The <see cref="TextBox"/> for the sales order number.</param>
        /// <param name="txtQty">The <see cref="TextBox"/> for the quantity.</param>
        /// <param name="txtTemper">The <see cref="TextBox"/> for the temper value.</param>
        public static void PopulateSawJobFields(
            SawJobInfo sawJobInfo,
            TextBox txtDie,
            TextBox txtSoNum,
            TextBox txtQty,
            TextBox txtTemper) {
            if (sawJobInfo == null || !sawJobInfo.HasData)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(txtDie.Text))
            {
                txtDie.Text = sawJobInfo.Die ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(txtSoNum.Text))
            {
                txtSoNum.Text = sawJobInfo.SoNum ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(txtQty.Text))
            {
                txtQty.Text = sawJobInfo.PcsNum ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(txtTemper.Text))
            {
                txtTemper.Text = sawJobInfo.Temper ?? string.Empty;
            }
        }

        /// <summary>
        /// Determines whether the saw job should be loaded based on the state of the provided text boxes.
        /// </summary>
        /// <param name="txtLayerId">The <see cref="TextBox"/> for the layer ID.</param>
        /// <param name="txtLastBasket">The <see cref="TextBox"/> for the last basket value.</param>
        /// <param name="txtDie">The <see cref="TextBox"/> for the die value.</param>
        /// <returns>
        /// True if both <paramref name="txtLayerId"/> and <paramref name="txtLastBasket"/> are not empty,
        /// and <paramref name="txtDie"/> is empty; otherwise, false.
        /// </returns>
        public static bool ShouldLoadSawJob(TextBox txtLayerId, TextBox txtLastBasket, TextBox txtDie) {
            return !string.IsNullOrWhiteSpace(txtLayerId.Text) &&
                   !string.IsNullOrWhiteSpace(txtLastBasket.Text) &&
                   string.IsNullOrWhiteSpace(txtDie.Text);
        }

        /// <summary>
        /// Updates the <paramref name="txtEpos"/> text box based on the values of the provided job-related text boxes.
        /// If the current and external job numbers and die values match, sets <paramref name="txtEpos"/> to the value of <paramref name="txtCpos"/>.
        /// Otherwise, increments <paramref name="txtCpos"/> by one if it is a valid integer, or sets <paramref name="txtEpos"/> to an empty string.
        /// </summary>
        /// <param name="txtCurrJ">The <see cref="TextBox"/> for the current job number.</param>
        /// <param name="txtExtJ">The <see cref="TextBox"/> for the external job number.</param>
        /// <param name="txtDie">The <see cref="TextBox"/> for the die value.</param>
        /// <param name="txtDieE">The <see cref="TextBox"/> for the external die value.</param>
        /// <param name="txtEpos">The <see cref="TextBox"/> to update with the new position value.</param>
        /// <param name="txtCpos">The <see cref="TextBox"/> containing the current position value.</param>
        public static void UpdateEpos(
            TextBox txtCurrJ,
            TextBox txtExtJ,
            TextBox txtDie,
            TextBox txtDieE,
            TextBox txtEpos,
            TextBox txtCpos) {
            txtEpos.Text = !string.IsNullOrWhiteSpace(txtExtJ.Text) &&
                txtCurrJ.Text.Trim() == txtExtJ.Text.Trim() &&
                txtDie.Text.Trim() == txtDieE.Text.Trim()
                ? txtCpos.Text.Trim()
                : int.TryParse(txtCpos.Text.Trim(), out int cpos) ? (cpos + 1).ToString() : string.Empty;
        }
    }
}
