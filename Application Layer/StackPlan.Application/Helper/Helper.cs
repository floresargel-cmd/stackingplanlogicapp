using StackPlan.Application.Models;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StackPlan.Application.Helper
{
    /// <summary>
    /// Provides utility methods for UI operations including TextBox population, 
    /// saw job field management, and position updates.
    /// </summary>
    public static class Helper
    {
        /// <summary>
        /// Asynchronously loads a value from a lookup function into a TextBox control,
        /// handling cross-thread invocation and control disposal scenarios.
        /// </summary>
        /// <param name="lookup">A function that takes a SQL server name and returns the corresponding value.</param>
        /// <param name="sqlServerName">The SQL server name to look up.</param>
        /// <param name="targetTextBox">The TextBox control to populate with the retrieved value.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="lookup"/> or <paramref name="targetTextBox"/> is null.
        /// </exception>
        /// <remarks>
        /// This method handles thread-safe operations by checking InvokeRequired and using BeginInvoke
        /// when necessary. It also safely handles disposed or disposing controls.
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
        /// Populates saw job related TextBox controls with values from a SawJobInfo object
        /// if the controls are currently empty.
        /// </summary>
        /// <param name="sawJobInfo">The SawJobInfo object containing saw job data.</param>
        /// <param name="txtDie">The TextBox control for the die value.</param>
        /// <param name="txtSoNum">The TextBox control for the sales order number.</param>
        /// <param name="txtQty">The TextBox control for the quantity/pieces number.</param>
        /// <param name="txtTemper">The TextBox control for the temper value.</param>
        /// <remarks>
        /// This method only populates TextBox controls that are empty or contain only whitespace.
        /// If <paramref name="sawJobInfo"/> is null or has no data, the method returns without making changes.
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
        /// <param name="txtLastBasket">The TextBox control containing the last basket value.</param>
        /// <param name="txtDie">The TextBox control containing the die value.</param>
        /// <returns>
        /// <c>true</c> if both layer ID and last basket contain values and die is empty; 
        /// otherwise, <c>false</c>.
        /// </returns>
        /// <remarks>
        /// This method enforces the business rule that a saw job should only be loaded when
        /// there is a layer ID and last basket value present, but no die value has been set yet.
        /// </remarks>
        public static bool ShouldLoadSawJob(TextBox txtLayerId, TextBox txtLastBasket, TextBox txtDie) {
            return !string.IsNullOrWhiteSpace(txtLayerId.Text) &&
                   !string.IsNullOrWhiteSpace(txtLastBasket.Text) &&
                   string.IsNullOrWhiteSpace(txtDie.Text);
        }

        /// <summary>
        /// Updates the extrusion position (Epos) TextBox based on comparison of current and extended job values.
        /// </summary>
        /// <param name="txtCurrJ">The TextBox control containing the current job value.</param>
        /// <param name="txtExtJ">The TextBox control containing the extended job value.</param>
        /// <param name="txtDie">The TextBox control containing the current die value.</param>
        /// <param name="txtDieE">The TextBox control containing the extended die value.</param>
        /// <param name="txtEpos">The TextBox control to update with the calculated extrusion position.</param>
        /// <param name="txtCpos">The TextBox control containing the current position value.</param>
        /// <remarks>
        /// <para>
        /// If the extended job exists and both the current job matches the extended job 
        /// and the die matches the extended die, the Epos is set to the current position value.
        /// </para>
        /// <para>
        /// Otherwise, if the current position is a valid integer, Epos is set to current position + 1.
        /// If the current position is not a valid integer, Epos is set to an empty string.
        /// </para>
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
