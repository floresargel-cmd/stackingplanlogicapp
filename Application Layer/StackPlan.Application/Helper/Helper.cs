using StackPlan.Application.Models;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StackPlan.Application.Helper
{
    /// <summary>
    /// Provides utility methods for UI operations and data manipulation in the StackPlan application.
    /// </summary>
    public static class Helper
    {
        /// <summary>
        /// Asynchronously loads a basket value into a TextBox control with thread-safe invocation handling.
        /// </summary>
        /// <param name="lookup">A function delegate that retrieves the value based on the SQL server name.</param>
        /// <param name="sqlServerName">The SQL server name used as a key for the lookup function.</param>
        /// <param name="targetTextBox">The TextBox control to populate with the retrieved value.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="lookup"/> or <paramref name="targetTextBox"/> is null.</exception>
        /// <remarks>
        /// This method safely handles cross-thread operations by checking if invocation is required.
        /// It also checks if the control is disposed before attempting to set its value.
        /// </remarks>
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
        /// Populates saw job-related TextBox controls with values from a <see cref="SawJobInfo"/> object.
        /// Only populates fields that are currently empty.
        /// </summary>
        /// <param name="sawJobInfo">The saw job information object containing the data to populate.</param>
        /// <param name="txtDie">The TextBox control for the die value.</param>
        /// <param name="txtSoNum">The TextBox control for the sales order number.</param>
        /// <param name="txtQty">The TextBox control for the quantity/pieces number.</param>
        /// <param name="txtTemper">The TextBox control for the temper value.</param>
        /// <remarks>
        /// This method only updates TextBox controls that are currently empty (null or whitespace).
        /// If <paramref name="sawJobInfo"/> is null or has no data, no fields are populated.
        /// </remarks>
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
        /// Determines whether a saw job should be loaded based on the current state of related TextBox controls.
        /// </summary>
        /// <param name="txtLayerId">The TextBox control containing the layer ID.</param>
        /// <param name="txtLastBasket">The TextBox control containing the last basket information.</param>
        /// <param name="txtDie">The TextBox control for the die value.</param>
        /// <returns>
        /// <c>true</c> if the layer ID and last basket have values and the die field is empty; otherwise, <c>false</c>.
        /// </returns>
        /// <remarks>
        /// A saw job should be loaded when there is a layer ID and last basket specified, but no die information yet.
        /// </remarks>
        public static bool ShouldLoadSawJob(TextBox txtLayerId, TextBox txtLastBasket, TextBox txtDie) {
            return !string.IsNullOrWhiteSpace(txtLayerId.Text) &&
                   !string.IsNullOrWhiteSpace(txtLastBasket.Text) &&
                   string.IsNullOrWhiteSpace(txtDie.Text);
        }

        /// <summary>
        /// Updates the Epos TextBox based on comparison of current and extension job values.
        /// </summary>
        /// <param name="txtCurrJ">The TextBox containing the current job value.</param>
        /// <param name="txtExtJ">The TextBox containing the extension job value.</param>
        /// <param name="txtDie">The TextBox containing the current die value.</param>
        /// <param name="txtDieE">The TextBox containing the extension die value.</param>
        /// <param name="txtEpos">The TextBox to update with the calculated Epos value.</param>
        /// <param name="txtCpos">The TextBox containing the current position value.</param>
        /// <remarks>
        /// If the current job matches the extension job and the dies match, the Epos is set to the current position.
        /// Otherwise, the Epos is set to the current position plus one. If the current position is not a valid integer,
        /// an empty string is set.
        /// </remarks>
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
