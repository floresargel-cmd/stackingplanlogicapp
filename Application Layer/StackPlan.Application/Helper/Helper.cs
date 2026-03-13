using StackPlan.Application.Models;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StackPlan.Application.Helper
{
    /// <summary>
    /// Provides utility methods for managing UI controls and form operations in the StackPlan application.
    /// </summary>
    public static class Helper
    {
        /// <summary>
        /// Asynchronously loads a basket value from a lookup function and sets it to the target TextBox in a thread-safe manner.
        /// </summary>
        /// <param name="lookup">A function that retrieves the basket value based on the SQL server name.</param>
        /// <param name="sqlServerName">The name of the SQL server to use for the lookup.</param>
        /// <param name="targetTextBox">The TextBox control where the retrieved value will be displayed.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="lookup"/> or <paramref name="targetTextBox"/> is null.</exception>
        /// <remarks>
        /// This method handles cross-thread UI updates using <see cref="Control.InvokeRequired"/> and <see>
        ///     <cref>Control.BeginInvoke</cref>
        /// </see>
        /// .
        /// If the TextBox is disposed or disposing, the operation completes without updating the control.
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
        /// Populates multiple TextBox controls with saw job information, only if the fields are currently empty.
        /// </summary>
        /// <param name="sawJobInfo">The <see cref="SawJobInfo"/> object containing the data to populate.</param>
        /// <param name="txtDie">The TextBox for the die number.</param>
        /// <param name="txtSoNum">The TextBox for the sales order number.</param>
        /// <param name="txtQty">The TextBox for the quantity (pieces number).</param>
        /// <param name="txtTemper">The TextBox for the temper specification.</param>
        /// <remarks>
        /// This method only populates fields that are empty or contain only whitespace.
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
        /// Determines whether a saw job should be loaded based on the state of related TextBox controls.
        /// </summary>
        /// <param name="txtLayerId">The TextBox containing the layer ID.</param>
        /// <param name="txtLastBasket">The TextBox containing the last basket information.</param>
        /// <param name="txtDie">The TextBox containing the die number.</param>
        /// <returns>
        /// <c>true</c> if both layer ID and last basket contain values, and die is empty; otherwise, <c>false</c>.
        /// </returns>
        /// <remarks>
        /// A saw job should be loaded when there is layer and basket information available but no die information present.
        /// </remarks>
        public static bool ShouldLoadSawJob(TextBox txtLayerId, TextBox txtLastBasket, TextBox txtDie) {
            return !string.IsNullOrWhiteSpace(txtLayerId.Text) &&
                   !string.IsNullOrWhiteSpace(txtLastBasket.Text) &&
                   string.IsNullOrWhiteSpace(txtDie.Text);
        }

        /// <summary>
        /// Updates the extended position (Epos) TextBox based on the comparison between current and extended job information.
        /// </summary>
        /// <param name="txtCurrJ">The TextBox containing the current job identifier.</param>
        /// <param name="txtExtJ">The TextBox containing the extended job identifier.</param>
        /// <param name="txtDie">The TextBox containing the current die number.</param>
        /// <param name="txtDieE">The TextBox containing the extended die number.</param>
        /// <param name="txtEpos">The TextBox where the calculated extended position will be set.</param>
        /// <param name="txtCpos">The TextBox containing the current position value.</param>
        /// <remarks>
        /// If the current job matches the extended job and the dies match, the extended position is set to the current position.
        /// Otherwise, the extended position is incremented by 1 from the current position.
        /// If the current position cannot be parsed as an integer, the extended position is set to an empty string.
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
