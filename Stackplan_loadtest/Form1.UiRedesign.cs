
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace StackPlan_LoadTest;

public partial class Form1 : Form
{
    private readonly TextBox txtQtyInThisBasket1 = new();
    private readonly TextBox txtQtyInThisBasket2 = new();
    private readonly Timer qtyInBasketRefreshTimer = new();

    private void StartQtyInBasketRefresh() {
        qtyInBasketRefreshTimer.Interval = 1000; // every 1 second
        qtyInBasketRefreshTimer.Tick += (s, e) =>
        {
            txtQtyInThisBasket1.Text = SumLayerTValues(Lbpress1).ToString();
            txtQtyInThisBasket2.Text = SumLayerTValues(Lbpress2).ToString();
        };

        qtyInBasketRefreshTimer.Start();
    }

    private int SumLayerTValues(ListBox layers) {
        int total = 0;

        foreach (object item in layers.Items)
        {
            string text = item?.ToString() ?? string.Empty;

            int tIndex = text.IndexOf("T=", StringComparison.OrdinalIgnoreCase);
            if (tIndex < 0)
            {
                continue;
            }

            string valuePart = text.Substring(tIndex + 2).Trim();

            if (int.TryParse(valuePart, out int tValue))
            {
                total += tValue;
            }
        }

        return total;
    }
    private void ApplyModernDashboardLayout() {
        SuspendLayout();

        // Keep original form-level defaults where possible.
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1600, 900);
        Text = string.IsNullOrWhiteSpace(Text) ? "Stack Plan Backend Data Processing" : Text;

        // Hide all buttons except button19
        foreach (Control ctrl in Controls)
        {
            if (ctrl is Button btn && btn != button19)
            {
                btn.Visible = false;
            }
        }

        // IMPORTANT:
        // We do not recreate controls. We reuse the original control instances so their existing
        // default values, Text, Checked, Visible, DataBindings, data source assignments, and event
        // handlers are preserved.
        Controls.Clear();

        TableLayoutPanel root = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12),
            BackColor = BackColor
        };
        _ = root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _ = root.RowStyles.Add(new RowStyle(SizeType.Absolute, 125F));
        _ = root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _ = root.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));
        Controls.Add(root);

        root.Controls.Add(BuildHeaderPanel(), 0, 0);
        root.Controls.Add(BuildMainContent(), 0, 1);
        root.Controls.Add(BuildFooterPanel(), 0, 2);

        ResumeLayout(true);
        StartQtyInBasketRefresh();
    }

    private Control BuildHeaderPanel() {
        Panel panel = CreateCardPanel(new Padding(20));
        panel.Height = 110;

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));

        Panel textPanel = new()
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };

        Label titleLabel = new()
        {
            AutoSize = true,
            Text = "StackPlan Processing Dashboard",
            Font = new Font("Segoe UI Semibold", 16F, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55),
            Location = new Point(0, 8)
        };

        Label subtitleLabel = new()
        {
            AutoSize = true,
            Text = "Operational view for Press 1 / Press 2, saw jobs, active dies, workflow execution, and diagnostics.",
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(107, 114, 128),
            Location = new Point(0, 42)
        };

        textPanel.Controls.Add(titleLabel);
        textPanel.Controls.Add(subtitleLabel);

        PictureBox logo = new()
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White
        };

        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "apexlogo.png");

        if (File.Exists(logoPath))
        {
            logo.Image = Image.FromFile(logoPath);
        }
        else
        {
            _ = MessageBox.Show("Logo not found: " + logoPath);
        }


        layout.Controls.Add(textPanel, 0, 0);
        layout.Controls.Add(logo, 1, 0);

        panel.Controls.Add(layout);

        return panel;
    }

    private Control BuildMainContent() {
        Panel host = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 0, 0, 10),
            BackColor = BackColor
        };

        SplitContainer split = new()
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 1280,
            BackColor = BackColor
        };

        split.Panel1.Padding = new Padding(0, 0, 0, 0);
        split.Panel2Collapsed = true; // hides the highlighted right panel
        split.Panel1.Controls.Add(BuildPressSection());

        host.Controls.Add(split);
        return host;
    }

    private Control BuildPressSection() {
        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(0, 0, 0, 8) // 👈 bottom gap
        };

        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        layout.RowStyles.Clear();
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 292F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 292F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        layout.Controls.Add(BuildPressCard(
            panel1,
            "Press 1 Overview",
            Color.FromArgb(0, 120, 212),
            txtCurrJ1, txtDie1, txtCpos1, txtTqtyC1, txtIBC1, txtCsawQTY1, txtLbasketC1, txtLayerIDC1, txtTemperC1, chkboxCStackplan1,
            txtPrevJ1, txtdieP1, txtPpos1, txtTqtyP1, txtIBP1, txtPsawQTY1, txtLbasketP1, txtLayerIDP1, txtTemperP1, chkboxPStackplan1,
            txtExtJ1, txtdieE1, txtEpos1, txtTqtyE1, txtIBE1, txtEsawQTY1, txtLbasketE1, txtLayerIDE1, txtTemperE1, chkboxEStackplan1,
            Lbpress1), 0, 0);

        layout.Controls.Add(BuildPressCard(
            panel2,
            "Press 2 Overview",
            Color.FromArgb(0, 153, 188),
            txtCurrJ2, txtDie2, txtCpos2, txtTqtyC2, txtIBC2, txtCsawQTY2, txtLbasketC2, txtLayerIDC2, txtTemperC2, chkboxCStackplan2,
            txtPrevJ2, txtdieP2, txtPpos2, txtTqtyP2, txtIBP2, txtPsawQTY2, txtLbasketP2, txtLayerIDP2, txtTemperP2, chkboxPStackplan2,
            txtExtJ2, txtdieE2, txtEpos2, txtTqtyE2, txtIBE2, txtEsawQTY2, txtLbasketE2, txtLayerIDE2, txtTemperE2, chkboxEStackplan2,
            Lbpress2), 0, 1);

        layout.Controls.Add(BuildDebugToolbar(), 0, 2);

        return layout;
    }

    private Control BuildPressCard(
    Panel host,
    string title,
    Color accent,
    TextBox currJob, TextBox currDie, TextBox currPos, TextBox currQty, TextBox currBasket, TextBox currSaw, TextBox currLast, TextBox currLayer, TextBox currTemper, CheckBox currStack,
    TextBox prevJob, TextBox prevDie, TextBox prevPos, TextBox prevQty, TextBox prevBasket, TextBox prevSaw, TextBox prevLast, TextBox prevLayer, TextBox prevTemper, CheckBox prevStack,
    TextBox extJob, TextBox extDie, TextBox extPos, TextBox extQty, TextBox extBasket, TextBox extSaw, TextBox extLast, TextBox extLayer, TextBox extTemper, CheckBox extStack,
    ListBox layers) {
        host.Controls.Clear();
        host.Padding = new Padding(14);
        host.Dock = DockStyle.Fill;
        host.BackColor = Color.White;
        host.BorderStyle = BorderStyle.FixedSingle;
        host.Margin = new Padding(0, 0, 0, 12);

        Panel header = new() { Dock = DockStyle.Top, Height = 42 };
        header.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 6, BackColor = accent });
        header.Controls.Add(new Label
        {
            AutoSize = true,
            Text = title,
            Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55),
            Location = new Point(16, 9)
        });

        TableLayoutPanel body = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 10, 0, 0)
        };

        _ = body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));
        _ = body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
        _ = body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28F));

        body.Controls.Add(
            BuildJobGroup("Previous Job", prevJob, prevDie, prevPos, prevQty, prevBasket, prevSaw, prevLast, prevLayer, prevTemper, prevStack),
            0, 0);

        body.Controls.Add(
           BuildCurrentJobGroupWithLayers("Current Job",
    currJob,
    currDie,
    currPos,
    currQty,
    currBasket,
    currSaw,
    currLast,
    currLayer,
    currTemper,
    host == panel1 ? txtQtyInThisBasket1 : txtQtyInThisBasket2,
    currStack,
    layers),
            1, 0);

        body.Controls.Add(
            BuildJobGroup("Extrusion Job", extJob, extDie, extPos, extQty, extBasket, extSaw, extLast, extLayer, extTemper, extStack),
            2, 0);

        host.Controls.Add(body);
        host.Controls.Add(header);
        return host;
    }

    private Control BuildCurrentJobGroupWithLayers(
    string title,
    TextBox job,
    TextBox die,
    TextBox pos,
    TextBox qty,
    TextBox qtyBasket,
    TextBox sawQty,
    TextBox lastBasket,
    TextBox layerId,
    TextBox temper,
    TextBox qtyInThisBasket,
    CheckBox stack,
    ListBox layers) {
        Panel card = CreateInnerCard();
        card.Margin = new Padding(0, 0, 12, 0);
        card.Padding = new Padding(10);

        Panel headerPanel = new()
        {
            Dock = DockStyle.Top,
            Height = 26
        };

        Label titleLabel = new()
        {
            Text = title,
            AutoSize = true,
            Location = new Point(0, 3),
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55)
        };

        stack.AutoSize = true;
        stack.Text = "StackPlan";
        stack.ForeColor = Color.FromArgb(31, 41, 55);
        stack.Dock = DockStyle.Right;
        stack.Margin = new Padding(0);

        headerPanel.Controls.Add(stack);
        headerPanel.Controls.Add(titleLabel);

        TableLayoutPanel content = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 2, 0, 0)
        };
        _ = content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64F));
        _ = content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));

        TableLayoutPanel table = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 5,
            Padding = new Padding(0, 0, 6, 0),
            Margin = new Padding(0)
        };

        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62F));
        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        for (int i = 0; i < 5; i++)
        {
            _ = table.RowStyles.Add(new RowStyle(SizeType.Absolute, 27F));
        }

        AddTwoColumnField(table, 0, "Job #", job, "Qty Across All Baskets", qtyBasket);
        AddTwoColumnField(table, 1, "Die", die, "Saw Qty", sawQty);
        AddTwoColumnField(table, 2, "Position", pos, "Last Basket", lastBasket);
        AddTwoColumnField(table, 3, "Quantity", qty, "Layer ID", layerId);
        AddTwoColumnField(table, 4, "Temper", temper, "Qty in this Basket", qtyInThisBasket);


        Panel layersPanel = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(6, 0, 0, 0),
            Margin = new Padding(0)
        };

        Label layersLabel = new()
        {
            Dock = DockStyle.Top,
            Height = 20,
            Text = "Layers",
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(55, 65, 81),
            TextAlign = ContentAlignment.BottomLeft
        };

        layers.Dock = DockStyle.Fill;
        layers.IntegralHeight = false;
        layers.Margin = new Padding(0);

        layersPanel.Controls.Add(layers);
        layersPanel.Controls.Add(layersLabel);

        content.Controls.Add(table, 0, 0);
        content.Controls.Add(layersPanel, 1, 0);

        card.Controls.Add(content);
        card.Controls.Add(headerPanel);

        return card;
    }

    private Control BuildJobGroup(
        string title,
        TextBox job,
        TextBox die,
        TextBox pos,
        TextBox qty,
        TextBox qtyBasket,
        TextBox sawQty,
        TextBox lastBasket,
        TextBox layerId,
        TextBox temper,
        CheckBox stack) {
        Panel card = CreateInnerCard();
        card.Margin = new Padding(0, 0, 12, 0);
        card.Padding = new Padding(10);

        Panel headerPanel = new()
        {
            Dock = DockStyle.Top,
            Height = 24
        };

        Label titleLabel = new()
        {
            Text = title,
            AutoSize = true,
            Location = new Point(0, 4),
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55)
        };

        stack.AutoSize = true;
        stack.Text = "StackPlan";
        stack.ForeColor = Color.FromArgb(31, 41, 55);
        stack.Dock = DockStyle.Right;
        stack.Margin = new Padding(0);

        headerPanel.Controls.Add(stack);
        headerPanel.Controls.Add(titleLabel);

        TableLayoutPanel table = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 5,
            Padding = new Padding(0, 2, 0, 0)
        };

        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));  // left label
        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));   // left value
        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78F));  // right label
        _ = table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));   // right value

        for (int i = 0; i < 5; i++)
        {
            _ = table.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
        }

        AddTwoColumnField(table, 0, "Job #", job, "Qty Across All Baskets", qtyBasket);
        AddTwoColumnField(table, 1, "Die", die, "Saw Qty", sawQty);
        AddTwoColumnField(table, 2, "Position", pos, "Last Basket", lastBasket);
        AddTwoColumnField(table, 3, "Quantity", qty, "Layer ID", layerId);
        AddTwoColumnField(table, 4, "Temper", temper, "", null);
        card.Controls.Add(table);
        card.Controls.Add(headerPanel);

        return card;
    }

    private void AddTwoColumnField(
        TableLayoutPanel table,
        int row,
        string leftLabelText,
        TextBox leftControl,
        string rightLabelText,
        TextBox rightControl) {
        Label leftLabel = new()
        {
            AutoSize = true,
            Text = leftLabelText,
            ForeColor = Color.FromArgb(75, 85, 99),
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 4, 6, 0)
        };

        leftControl.Dock = DockStyle.Fill;
        leftControl.BackColor = Color.White;
        leftControl.ForeColor = Color.FromArgb(31, 41, 55);
        leftControl.BorderStyle = BorderStyle.FixedSingle;
        leftControl.Margin = new Padding(0, 1, 8, 1);

        table.Controls.Add(leftLabel, 0, row);
        table.Controls.Add(leftControl, 1, row);

        if (!string.IsNullOrWhiteSpace(rightLabelText) && rightControl != null)
        {
            Label rightLabel = new()
            {
                AutoSize = true,
                Text = rightLabelText,
                ForeColor = Color.FromArgb(75, 85, 99),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 6, 0)
            };

            rightControl.Dock = DockStyle.Fill;
            rightControl.BackColor = Color.White;
            rightControl.ForeColor = Color.FromArgb(31, 41, 55);
            rightControl.BorderStyle = BorderStyle.FixedSingle;
            rightControl.Margin = new Padding(0, 1, 0, 1);

            table.Controls.Add(rightLabel, 2, row);
            table.Controls.Add(rightControl, 3, row);
        }
        else
        {
            Panel emptyLabel = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };
            Panel emptyValue = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };

            table.Controls.Add(emptyLabel, 2, row);
            table.Controls.Add(emptyValue, 3, row);
        }
    }

    private Control BuildTabbedDataSection() {
        TabControl tabs = new()
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F)
        };

        TabPage sawJobs = new("Saw Jobs") { BackColor = BackColor };
        TabPage activeDie = new("Active Die") { BackColor = BackColor };
        TabPage epics = new("Epics Production") { BackColor = BackColor };
        TabPage diagnostics = new("Diagnostics") { BackColor = BackColor };
        TabPage misc = new("Other Data") { BackColor = BackColor };

        sawJobs.Controls.Add(BuildSawJobsLayout());
        activeDie.Controls.Add(BuildActiveDieLayout());
        epics.Controls.Add(BuildEpicsLayout());
        diagnostics.Controls.Add(BuildDiagnosticsLayout());
        misc.Controls.Add(BuildMiscLayout());

        tabs.TabPages.Add(sawJobs);
        tabs.TabPages.Add(activeDie);
        tabs.TabPages.Add(epics);
        tabs.TabPages.Add(diagnostics);
        tabs.TabPages.Add(misc);

        return tabs;
    }

    private Control BuildSawJobsLayout() {
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4) };
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.Controls.Add(BuildGridCard("Press 1 Current Saw Jobs", dataGridView2, btnLoadSAW1), 0, 0);
        layout.Controls.Add(BuildGridCard("Press 2 Current Saw Jobs", dataGridView3, btnLoadSAW2), 0, 1);
        return layout;
    }

    private Control BuildActiveDieLayout() {
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4) };
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.Controls.Add(BuildGridCard("Press 1 Active Die", dataGridView7, null), 0, 0);
        layout.Controls.Add(BuildGridCard("Press 2 Active Die", dataGridView8, null), 0, 1);
        return layout;
    }

    private Control BuildEpicsLayout() {
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4) };
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.Controls.Add(BuildGridCard("EpicsProduction2 - Press 1", dataGridView9, null), 0, 0);
        layout.Controls.Add(BuildGridCard("EpicsProduction2 - Press 2", dataGridView10, null), 0, 1);
        return layout;
    }

    private Control BuildDiagnosticsLayout() {
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(4) };
        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        layout.Controls.Add(BuildGridCard("Current Stack Snapshot", dataGridView4, null), 0, 0);
        layout.Controls.Add(BuildGridCard("Workflow Queue", dataGridView1, null), 1, 0);
        layout.Controls.Add(BuildGridCard("Build / Source Data", dataGridView5, button1), 0, 1);
        layout.Controls.Add(BuildGridCard("Additional Diagnostics", dataGridView6, null), 1, 1);
        return layout;
    }

    private Control BuildMiscLayout() {
        Panel panel = CreateCardPanel(new Padding(16));
        Label info = new()
        {
            Dock = DockStyle.Top,
            Height = 160,
            Font = new Font("Segoe UI", 10F),
            ForeColor = Color.FromArgb(55, 65, 81),
            Text = "Use this area for future supporting grids, logs, or summaries. This redesigned version keeps your original control instances and visible default values."
        };
        panel.Controls.Add(info);
        return panel;
    }

    private Control BuildGridCard(string title, DataGridView grid, Button actionButton) {
        Panel card = CreateCardPanel(new Padding(12));
        card.Margin = new Padding(0, 0, 0, 12);

        Panel header = new() { Dock = DockStyle.Top, Height = 38 };
        Label label = new()
        {
            AutoSize = true,
            Text = title,
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(31, 41, 55),
            Location = new Point(0, 8)
        };
        header.Controls.Add(label);

        if (actionButton != null)
        {
            StyleSecondaryButton(actionButton, actionButton.Text, 110, 30);
            actionButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            actionButton.Location = new Point(640, 4);
            header.Controls.Add(actionButton);
        }

        StyleGrid(grid);
        grid.Dock = DockStyle.Fill;

        card.Controls.Add(grid);
        card.Controls.Add(header);
        return card;
    }

    private Control BuildDebugToolbar() {
        FlowLayoutPanel flow = new()
        {
            Dock = DockStyle.Fill,
            WrapContents = true,
            AutoScroll = true,
            Padding = new Padding(10),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        Button[] buttons =
        [
            btnLoadData, button2, btntemperupdate, btnStartP1, btnStartP2, button4, button5, button6, button7,
            button8, button9, button10, button11, button12, button13, button14, button15, button16,
            button17, button18, button20, button21, button22, button23, button24, button25, button26,
            button27, button28, button29, button30, button31, button32, button33, button34, button35,
            button36, button37, button38, button39, button40
        ];

        foreach (Button button in buttons)
        {
            if (button == null)
            {
                continue;
            }
            // Keep original Visible flag from designer/code-behind.
            // Only add buttons that were originally visible.
            if (!button.Visible)
            {
                continue;
            }

            StyleDebugButton(button);
            flow.Controls.Add(button);
        }

        return flow;
    }

    private Control BuildFooterPanel() {
        Panel panel = CreateCardPanel(new Padding(16));
        panel.Margin = new Padding(0, 8, 0, 0); // 👈 separates from main content

        TableLayoutPanel layout = new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };

        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _ = layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180F));

        _ = layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _ = layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        Label lbl = new()
        {
            Text = "Workflow Progress",
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
            AutoSize = true,
            Anchor = AnchorStyles.Left
        };

        progressBar1.Dock = DockStyle.Fill;
        progressBar1.Height = 22;

        button19.Visible = true;
        button19.Width = 160;
        button19.Height = 32;
        button19.Anchor = AnchorStyles.Right;

        layout.Controls.Add(lbl, 0, 0);
        layout.Controls.Add(button19, 1, 0);
        layout.Controls.Add(progressBar1, 0, 1);
        layout.SetColumnSpan(progressBar1, 2);

        panel.Controls.Add(layout);

        return panel;
    }

    private Panel CreateCardPanel(Padding padding) {
        return new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = padding,
            Margin = new Padding(0, 0, 0, 12)
        };
    }

    private Panel CreateInnerCard() {
        return new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(249, 250, 251),
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    private void StyleGrid(DataGridView grid) {
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(243, 244, 246);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(17, 24, 39);
        grid.GridColor = Color.FromArgb(229, 231, 235);
    }

    private void StyleSecondaryButton(Button button, string text, int width, int height) {
        button.Text = text;
        button.Size = new Size(width, height);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
        button.BackColor = Color.White;
        button.ForeColor = Color.FromArgb(31, 41, 55);
        button.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
        button.Margin = new Padding(0, 0, 8, 0);
        button.UseVisualStyleBackColor = false;
    }

    private void StyleDebugButton(Button button) {
        button.AutoSize = false;
        button.Size = new Size(170, 38);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
        button.BackColor = Color.FromArgb(249, 250, 251);
        button.ForeColor = Color.FromArgb(31, 41, 55);
        button.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular);
        button.Margin = new Padding(0, 0, 8, 8);
        button.UseVisualStyleBackColor = false;
    }
}


