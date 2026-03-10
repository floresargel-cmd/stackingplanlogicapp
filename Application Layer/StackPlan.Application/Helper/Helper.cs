using System;
using System.Windows.Forms;

namespace StackPlan.Application.Helper
{
    public static class Helper
    {
        public static void LoadBasketValueToTextBox(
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

            targetTextBox.Text = lookup(sqlServerName) ?? string.Empty;
        }
    }
}
