using StackPlan.Application.Models;
using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StackPlan.Application.Helper
{
    public static class Helper
    {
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

        public static bool ShouldLoadSawJob(TextBox txtLayerId, TextBox txtLastBasket, TextBox txtDie) {
            return !string.IsNullOrWhiteSpace(txtLayerId.Text) &&
                   !string.IsNullOrWhiteSpace(txtLastBasket.Text) &&
                   string.IsNullOrWhiteSpace(txtDie.Text);
        }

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
