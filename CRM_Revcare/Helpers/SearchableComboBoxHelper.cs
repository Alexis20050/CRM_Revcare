#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Replaces a large WinForms ComboBox with a modern searchable input + owner-drawn floating results popup,
/// keeping the backing ComboBox synchronized so existing SelectedItem / SelectedIndexChanged handlers work unchanged.
/// </summary>
internal static class SearchableComboBoxHelper
{
    public static void Attach(Form hostForm, ComboBox backingCombo, IReadOnlyList<TenantChoice> choices, string placeholder)
    {
        if (backingCombo.Parent is not TableLayoutPanel layout) return;
        var cell = layout.GetPositionFromControl(backingCombo);
        if (cell.Column < 0 || cell.Row < 0) return;

        backingCombo.Visible = false;

        var container = new BufferedPanel
        {
            Height = 32,
            Dock = backingCombo.Dock,
            Anchor = backingCombo.Anchor,
            Margin = backingCombo.Margin,
            Width = backingCombo.Width,
            BackColor = Color.White,
            Padding = new Padding(8, 5, 6, 4)
        };
        if (backingCombo.Dock == DockStyle.None)
            container.Size = new Size(Math.Max(backingCombo.Width, 260), 32);

        bool focused = false;
        container.Paint += (_, e) =>
        {
            var borderColor = focused ? RevCareTheme.Primary : RevCareTheme.Border;
            using var pen = new Pen(borderColor, focused ? 1.5f : 1f);
            e.Graphics.DrawRectangle(pen, 0, 0, container.Width - 1, container.Height - 1);
        };

        var iconLabel = new Label
        {
            Text = "🔍",
            Dock = DockStyle.Left,
            Width = 22,
            Font = new Font("Segoe UI", 9F),
            ForeColor = RevCareTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.IBeam
        };

        var clearBtn = new Label
        {
            Text = "✕",
            Dock = DockStyle.Right,
            Width = 20,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand,
            Visible = false
        };

        var selectBtn = new Label
        {
            Text = "🔍 Select",
            Dock = DockStyle.Right,
            Width = 76,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 58, 95),
            BackColor = Color.FromArgb(241, 245, 249),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand,
            Margin = new Padding(4, 0, 0, 0)
        };

        var dropBtn = new Label
        {
            Text = "▾",
            Dock = DockStyle.Right,
            Width = 24,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand
        };

        var input = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = RevCareTheme.TextPrimary,
            BackColor = Color.White,
            PlaceholderText = placeholder
        };

        container.Controls.Add(input);
        container.Controls.Add(clearBtn);
        container.Controls.Add(dropBtn);
        container.Controls.Add(selectBtn);
        container.Controls.Add(iconLabel);

        // Floating dropdown popup hosted on the form
        var popupPanel = new BufferedPanel
        {
            Visible = false,
            BackColor = Color.White,
            Padding = new Padding(1),
            Height = 200
        };
        popupPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(RevCareTheme.Border, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, popupPanel.Width - 1, popupPanel.Height - 1);
        };

        var listBox = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 28,
            Font = new Font("Segoe UI", 9.25F),
            IntegralHeight = false
        };
        listBox.DrawItem += (_, e) =>
        {
            if (e.Index < 0 || e.Index >= listBox.Items.Count) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using var bg = new SolidBrush(selected ? RevCareTheme.SelectedRow : (e.Index % 2 == 1 ? RevCareTheme.AltRow : Color.White));
            e.Graphics.FillRectangle(bg, e.Bounds);

            string text = listBox.Items[e.Index]?.ToString() ?? "";
            if (listBox.Items[e.Index] is TenantChoice tc) text = tc.Label;

            var textRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, e.Font, textRect, RevCareTheme.TextPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };

        var emptyLbl = new Label
        {
            Text = "No matching records",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F, FontStyle.Italic),
            ForeColor = RevCareTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Visible = false
        };

        popupPanel.Controls.Add(listBox);
        popupPanel.Controls.Add(emptyLbl);
        hostForm.Controls.Add(popupPanel);

        bool syncing = false;

        void SyncInputFromCombo()
        {
            if (syncing) return;
            syncing = true;
            try
            {
                if (backingCombo.SelectedItem is TenantChoice tc && tc.Value != null)
                {
                    input.Text = tc.Label;
                    clearBtn.Visible = true;
                }
                else
                {
                    input.Text = "";
                    clearBtn.Visible = false;
                }
            }
            finally { syncing = false; }
        }

        void RefreshList(string query)
        {
            var tokens = string.IsNullOrWhiteSpace(query)
                ? Array.Empty<string>()
                : query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var matches = tokens.Length == 0
                ? choices.ToList()
                : choices.Where(c => tokens.All(t => c.Label.Contains(t, StringComparison.OrdinalIgnoreCase))).ToList();

            listBox.BeginUpdate();
            try
            {
                listBox.Items.Clear();
                foreach (var m in matches) listBox.Items.Add(m);
                if (matches.Count > 0)
                {
                    int curIdx = backingCombo.SelectedItem is TenantChoice cur ? matches.IndexOf(cur) : -1;
                    listBox.SelectedIndex = curIdx >= 0 ? curIdx : 0;
                }
            }
            finally { listBox.EndUpdate(); }

            emptyLbl.Visible = matches.Count == 0;
            listBox.Visible = matches.Count > 0;
            int rows = Math.Clamp(matches.Count, 1, 7);
            popupPanel.Height = (matches.Count == 0 ? 44 : rows * 28) + 4;
        }

        string EffectiveBrowseQuery()
        {
            if (backingCombo.SelectedItem is TenantChoice cur && string.Equals(input.Text, cur.Label, StringComparison.Ordinal))
                return "";
            return input.Text;
        }

        void ShowPopup()
        {
            if (hostForm.IsDisposed) return;
            var screenPt = container.Parent!.PointToScreen(new Point(container.Left, container.Bottom + 2));
            var formPt = hostForm.PointToClient(screenPt);
            popupPanel.Location = formPt;
            int maxW = Math.Max(container.Width, hostForm.ClientSize.Width - formPt.X - 14);
            popupPanel.Width = Math.Min(Math.Max(container.Width, 520), maxW);
            popupPanel.Visible = true;
            popupPanel.BringToFront();
        }

        void HidePopup() => popupPanel.Visible = false;

        void CommitChoice(TenantChoice? choice)
        {
            syncing = true;
            try
            {
                backingCombo.SelectedItem = choice;
                input.Text = choice?.Label ?? "";
                clearBtn.Visible = choice != null;
                HidePopup();
            }
            finally { syncing = false; }
        }

        bool formShown = hostForm.Visible;
        hostForm.Shown += (_, _) => formShown = true;

        var tip = new ToolTip();
        int lastHoverIdx = -1;

        SyncInputFromCombo();
        backingCombo.SelectedIndexChanged += (_, _) => SyncInputFromCombo();

        iconLabel.Click += (_, _) => { input.Focus(); input.SelectAll(); RefreshList(EffectiveBrowseQuery()); ShowPopup(); };
        selectBtn.Click += (_, _) =>
        {
            HidePopup();
            var picked = ShowModalPicker(hostForm, placeholder, choices, backingCombo.SelectedItem as TenantChoice);
            if (picked != null) CommitChoice(picked);
        };
        dropBtn.Click += (_, _) =>
        {
            if (popupPanel.Visible) { HidePopup(); return; }
            input.Focus();
            input.SelectAll();
            RefreshList(EffectiveBrowseQuery());
            ShowPopup();
        };
        input.Enter += (_, _) =>
        {
            focused = true;
            container.Invalidate();
            if (formShown)
            {
                RefreshList(EffectiveBrowseQuery());
                ShowPopup();
            }
        };
        input.Click += (_, _) => { if (!popupPanel.Visible) { RefreshList(EffectiveBrowseQuery()); ShowPopup(); } };
        input.TextChanged += (_, _) =>
        {
            if (syncing) return;
            clearBtn.Visible = !string.IsNullOrEmpty(input.Text);
            if (string.IsNullOrWhiteSpace(input.Text))
            {
                syncing = true;
                try { backingCombo.SelectedIndex = -1; }
                finally { syncing = false; }
            }
            RefreshList(input.Text);
            if (input.Focused) ShowPopup();
        };

        input.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down && listBox.Items.Count > 0)
            {
                e.Handled = true;
                if (!popupPanel.Visible) { RefreshList(input.Text); ShowPopup(); }
                else if (listBox.SelectedIndex < listBox.Items.Count - 1) listBox.SelectedIndex++;
            }
            else if (e.KeyCode == Keys.Up && listBox.Items.Count > 0)
            {
                e.Handled = true;
                if (listBox.SelectedIndex > 0) listBox.SelectedIndex--;
            }
            else if (e.KeyCode == Keys.Enter && popupPanel.Visible && listBox.SelectedItem is TenantChoice chosen)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                CommitChoice(chosen);
            }
            else if (e.KeyCode == Keys.Escape && popupPanel.Visible)
            {
                e.Handled = true;
                HidePopup();
            }
        };

        listBox.MouseMove += (_, e) =>
        {
            int idx = listBox.IndexFromPoint(e.Location);
            if (idx >= 0 && idx < listBox.Items.Count)
            {
                if (listBox.SelectedIndex != idx) listBox.SelectedIndex = idx;
                if (lastHoverIdx != idx)
                {
                    lastHoverIdx = idx;
                    string full = listBox.Items[idx] is TenantChoice tc ? tc.Label : (listBox.Items[idx]?.ToString() ?? "");
                    tip.SetToolTip(listBox, full);
                }
            }
        };

        listBox.MouseUp += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            int idx = listBox.IndexFromPoint(e.Location);
            if (idx >= 0 && idx < listBox.Items.Count && listBox.Items[idx] is TenantChoice chosen)
                CommitChoice(chosen);
        };

        clearBtn.Click += (_, _) =>
        {
            CommitChoice(null);
            input.Focus();
            RefreshList("");
            ShowPopup();
        };

        void CloseIfOutside()
        {
            if (!input.Focused && !listBox.Focused)
            {
                focused = false;
                container.Invalidate();
                HidePopup();
            }
        }
        input.Leave += (_, _) => hostForm.BeginInvoke((Action)CloseIfOutside);
        listBox.Leave += (_, _) => hostForm.BeginInvoke((Action)CloseIfOutside);

        layout.Controls.Add(container, cell.Column, cell.Row);
    }

    private static TenantChoice? ShowModalPicker(
        Form owner,
        string titleHint,
        IReadOnlyList<TenantChoice> choices,
        TenantChoice? current)
    {
        using var dlg = new Form
        {
            Text = string.IsNullOrWhiteSpace(titleHint) ? "Select Record" : titleHint.Replace("...", "").Trim(),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(640, 440),
            BackColor = Color.White
        };

        var top = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(14, 10, 14, 10), BackColor = Color.FromArgb(248, 250, 252) };
        var txtSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10F),
            PlaceholderText = "Type name, phone, plate, reference, or ID..."
        };
        top.Controls.Add(txtSearch);

        var lblCount = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 22,
            Padding = new Padding(14, 0, 14, 0),
            Font = new Font("Segoe UI", 8.5F),
            ForeColor = RevCareTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var grid = new BufferedDataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            RowHeadersVisible = false,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(236, 240, 246),
            ColumnHeadersHeight = 32,
            RowTemplate = { Height = 30 }
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 58, 95);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Record", HeaderText = "Available Records (Double-click or press Enter to select)", SortMode = DataGridViewColumnSortMode.NotSortable });

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(14, 9, 14, 9), BackColor = Color.FromArgb(248, 250, 252) };
        var btnSelect = new Button { Text = "Select", Dock = DockStyle.Right, Width = 96, Enabled = false };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Dock = DockStyle.Right, Width = 86 };
        RevCareTheme.StylePrimaryButton(btnSelect);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        bottom.Controls.Add(btnSelect);
        bottom.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 });
        bottom.Controls.Add(btnCancel);
        dlg.CancelButton = btnCancel;

        var filtered = new List<TenantChoice>();
        void BindGrid()
        {
            var tokens = string.IsNullOrWhiteSpace(txtSearch.Text)
                ? Array.Empty<string>()
                : txtSearch.Text.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            filtered = tokens.Length == 0
                ? choices.ToList()
                : choices.Where(c => tokens.All(t => c.Label.Contains(t, StringComparison.OrdinalIgnoreCase))).ToList();

            grid.Rows.Clear();
            foreach (var item in filtered)
                grid.Rows.Add(item.Label);

            lblCount.Text = $"{filtered.Count} of {choices.Count} record(s)";
            if (filtered.Count > 0)
            {
                int idx = current != null ? filtered.IndexOf(current) : 0;
                if (idx < 0) idx = 0;
                grid.Rows[idx].Selected = true;
                grid.CurrentCell = grid.Rows[idx].Cells[0];
            }
            btnSelect.Enabled = grid.CurrentRow != null && grid.CurrentRow.Index >= 0 && grid.CurrentRow.Index < filtered.Count;
        }

        TenantChoice? chosen = null;
        void Confirm()
        {
            if (grid.CurrentRow != null && grid.CurrentRow.Index >= 0 && grid.CurrentRow.Index < filtered.Count)
            {
                chosen = filtered[grid.CurrentRow.Index];
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
        }

        txtSearch.TextChanged += (_, _) => BindGrid();
        grid.SelectionChanged += (_, _) => btnSelect.Enabled = grid.CurrentRow != null && grid.CurrentRow.Index >= 0 && grid.CurrentRow.Index < filtered.Count;
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Confirm(); };
        btnSelect.Click += (_, _) => Confirm();
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down && grid.Rows.Count > 0)
            {
                e.Handled = true;
                int next = Math.Min((grid.CurrentRow?.Index ?? -1) + 1, grid.Rows.Count - 1);
                grid.Rows[next].Selected = true;
                grid.CurrentCell = grid.Rows[next].Cells[0];
            }
            else if (e.KeyCode == Keys.Up && grid.Rows.Count > 0)
            {
                e.Handled = true;
                int prev = Math.Max((grid.CurrentRow?.Index ?? 1) - 1, 0);
                grid.Rows[prev].Selected = true;
                grid.CurrentCell = grid.Rows[prev].Cells[0];
            }
            else if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                Confirm();
            }
        };

        dlg.Controls.Add(grid);
        dlg.Controls.Add(lblCount);
        dlg.Controls.Add(top);
        dlg.Controls.Add(bottom);
        dlg.Shown += (_, _) => { BindGrid(); txtSearch.Focus(); };
        dlg.ShowDialog(owner);
        return chosen;
    }
}
