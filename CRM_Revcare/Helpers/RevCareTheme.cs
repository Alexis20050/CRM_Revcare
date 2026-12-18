#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Centralized enterprise desktop theme, typography, status colors, and display formatting.
/// </summary>
internal static class RevCareTheme
{
    public static readonly Color SidebarBg = Color.FromArgb(0x0A, 0x1E, 0x46);
    public static readonly Color SidebarHover = Color.FromArgb(0x13, 0x2D, 0x61);
    public static readonly Color ActiveNav = Color.FromArgb(0x1D, 0x63, 0xED);
    public static readonly Color Primary = Color.FromArgb(0x1D, 0x63, 0xED);
    public static readonly Color PrimaryHover = Color.FromArgb(0x15, 0x4E, 0xC4);
    public static readonly Color AccentSky = Color.FromArgb(0x38, 0xBD, 0xF8);
    public static readonly Color AppBg = Color.FromArgb(0xF4, 0xF7, 0xFB);
    public static readonly Color ContentBg = Color.FromArgb(0xFF, 0xFF, 0xFF);
    public static readonly Color TextPrimary = Color.FromArgb(0x0F, 0x17, 0x2A);
    public static readonly Color TextSecondary = Color.FromArgb(0x64, 0x74, 0x8B);
    public static readonly Color Border = Color.FromArgb(0xDC, 0xE4, 0xF0);
    public static readonly Color GridHeader = Color.FromArgb(0xEE, 0xF3, 0xFA);
    public static readonly Color AltRow = Color.FromArgb(0xF8, 0xFA, 0xFD);
    public static readonly Color SelectedRow = Color.FromArgb(0xE0, 0xEC, 0xFF);
    public static readonly Color Success = Color.FromArgb(0x16, 0x80, 0x3D);
    public static readonly Color SuccessBg = Color.FromArgb(0xDC, 0xFC, 0xE7);
    public static readonly Color Warning = Color.FromArgb(0xB7, 0x79, 0x1F);
    public static readonly Color WarningBg = Color.FromArgb(0xFE, 0xF3, 0xC7);
    public static readonly Color Danger = Color.FromArgb(0xDC, 0x26, 0x26);
    public static readonly Color DangerBg = Color.FromArgb(0xFE, 0xE2, 0xE2);

    private static readonly TimeZoneInfo ManilaZone = TimeZoneInfo.FindSystemTimeZoneById("Singapore Standard Time");

    public static void StyleSidebarNavButton(RadioButton btn)
    {
        btn.Appearance = Appearance.Button;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.CheckedBackColor = ActiveNav;
        btn.FlatAppearance.MouseOverBackColor = SidebarHover;
        btn.BackColor = btn.Checked ? ActiveNav : SidebarBg;
        btn.ForeColor = btn.Checked ? Color.White : Color.FromArgb(203, 213, 225);
        btn.Font = new Font("Segoe UI", 10F, btn.Checked ? FontStyle.Bold : FontStyle.Regular);
        btn.TextAlign = ContentAlignment.MiddleLeft;
        btn.Padding = new Padding(14, 0, 10, 0);
        btn.Cursor = Cursors.Hand;
        btn.Paint += (s, pe) =>
        {
            if (s is RadioButton rb && rb.Checked)
            {
                using var bar = new SolidBrush(AccentSky);
                pe.Graphics.FillRectangle(bar, 0, 4, 4, Math.Max(0, rb.Height - 8));
            }
        };
    }

    private static void AttachEnabledVisuals(Button btn, Color enabledBack, Color enabledFore, int enabledBorderSize, Color enabledBorderColor)
    {
        void Sync()
        {
            if (btn.Enabled)
            {
                btn.BackColor = enabledBack;
                btn.ForeColor = enabledFore;
                btn.FlatAppearance.BorderSize = enabledBorderSize;
                btn.FlatAppearance.BorderColor = enabledBorderColor;
            }
            else
            {
                btn.BackColor = Color.FromArgb(0xE2, 0xE8, 0xF0);
                btn.ForeColor = Color.FromArgb(0x64, 0x74, 0x8B);
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = Border;
            }
        }

        btn.UseVisualStyleBackColor = false;
        btn.EnabledChanged += (_, _) => Sync();
        Sync();
    }

    public static void StylePrimaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.MouseOverBackColor = PrimaryHover;
        btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btn.Height = Math.Max(36, btn.Height);
        btn.Cursor = Cursors.Hand;
        AttachEnabledVisuals(btn, Primary, Color.White, 0, Primary);
    }

    public static void StyleSecondaryButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.MouseOverBackColor = AltRow;
        btn.Font = new Font("Segoe UI", 9.5F);
        btn.Height = Math.Max(36, btn.Height);
        btn.Cursor = Cursors.Hand;
        AttachEnabledVisuals(btn, ContentBg, TextPrimary, 1, Border);
    }

    public static void StyleDangerButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(254, 226, 226);
        btn.Font = new Font("Segoe UI", 9.5F);
        btn.Height = Math.Max(36, btn.Height);
        btn.Cursor = Cursors.Hand;
        AttachEnabledVisuals(btn, Color.FromArgb(254, 242, 242), Danger, 1, Color.FromArgb(252, 165, 165));
    }

    public static void StyleSuccessButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 252, 231);
        btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btn.Height = Math.Max(34, btn.Height);
        btn.Cursor = Cursors.Hand;
        AttachEnabledVisuals(btn, Color.FromArgb(240, 253, 244), Success, 1, Color.FromArgb(134, 239, 172));
    }

    public static void StyleCompletionButton(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x15, 0x6D, 0x34);
        btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btn.Height = Math.Max(34, btn.Height);
        btn.Cursor = Cursors.Hand;
        AttachEnabledVisuals(btn, Success, Color.White, 0, Success);
    }

    public static void StyleEnterpriseGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeColumns = true;
        grid.AllowUserToResizeRows = false;
        grid.AllowUserToOrderColumns = false;
        grid.MultiSelect = false;
        grid.TabStop = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        grid.ScrollBars = ScrollBars.Both;
        grid.BackgroundColor = ContentBg;
        grid.RowHeadersVisible = false;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Border;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 40;
        grid.RowTemplate.Height = 36;
        grid.ShowCellToolTips = true;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = GridHeader,
            ForeColor = TextPrimary,
            SelectionBackColor = GridHeader,
            SelectionForeColor = TextPrimary,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Padding(8, 0, 8, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = ContentBg,
            ForeColor = TextPrimary,
            SelectionBackColor = SelectedRow,
            SelectionForeColor = TextPrimary,
            Font = new Font("Segoe UI", 9.75F),
            Padding = new Padding(8, 2, 8, 2),
            WrapMode = DataGridViewTriState.False
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AltRow,
            ForeColor = TextPrimary,
            SelectionBackColor = SelectedRow,
            SelectionForeColor = TextPrimary,
            Font = new Font("Segoe UI", 9.75F),
            Padding = new Padding(8, 2, 8, 2),
            WrapMode = DataGridViewTriState.False
        };
    }

    public static string FormatRoleDisplayName(string? role) => (role ?? "").Trim() switch
    {
        "OwnerManager" => "Owner / Manager",
        "BranchManager" => "Branch Manager",
        "ServiceAdvisor" => "Service Advisor",
        "LeadMechanic" => "Lead Mechanic",
        "AutomotiveMechanic" => "Automotive Mechanic",
        "DetailingTechnician" => "Detailing Technician",
        "SuperAdmin" => "Super Admin",
        var r when !string.IsNullOrWhiteSpace(r) => r,
        _ => "Staff"
    };

    public static string FormatUtcTimestamp(string? raw, string missingText = "Not recorded")
    {
        if (string.IsNullOrWhiteSpace(raw)) return missingText;
        if (!DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto))
            return missingText;
        if (dto.Year <= 1900) return missingText;
        var local = TimeZoneInfo.ConvertTime(dto, ManilaZone);
        return local.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);
    }

    public static string FormatKnownTimestamp(string? raw, string missingText = "Unknown")
    {
        if (string.IsNullOrWhiteSpace(raw)) return missingText;
        if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dt))
            return missingText;
        if (dt <= new DateTime(1900, 1, 1)) return missingText;
        return dt.ToString("d MMM yyyy, h:mm tt", CultureInfo.InvariantCulture);
    }

    public static string FormatPeso(string? raw, string missingText = "Not available")
    {
        if (string.IsNullOrWhiteSpace(raw)) return missingText;
        if (!decimal.TryParse(raw, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var val))
            return missingText;
        return $"₱{val:N2}";
    }

    public static string TruncatePreview(string? value, int maxLen = 64)
    {
        if (string.IsNullOrWhiteSpace(value)) return "—";
        string clean = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return clean.Length <= maxLen ? clean : clean[..(maxLen - 1)] + "…";
    }

    public static DialogResult ShowStatusDialog(
        IWin32Window? owner,
        string windowTitle,
        string headline,
        string badgeText,
        Color badgeBg,
        Color badgeFg,
        IReadOnlyList<(string Label, string Value)>? details = null,
        string? helperText = null,
        string primaryButtonText = "Done",
        string? secondaryButtonText = null)
    {
        using var dlg = new Form
        {
            Text = windowTitle,
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            BackColor = ContentBg,
            Font = new Font("Segoe UI", 9.5F),
            ClientSize = new Size(490, 260)
        };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = SidebarBg,
            Padding = new Padding(18, 0, 18, 0)
        };
        var lblHeader = new Label
        {
            Text = windowTitle,
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var badgeHost = new Panel { Dock = DockStyle.Right, Width = 170, BackColor = SidebarBg };
        var lblBadge = new Label
        {
            Text = badgeText.Trim().ToUpperInvariant(),
            AutoSize = true,
            BackColor = badgeBg,
            ForeColor = badgeFg,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            Padding = new Padding(9, 4, 9, 4),
            UseMnemonic = false
        };
        void PositionBadge()
        {
            lblBadge.Location = new Point(
                Math.Max(0, badgeHost.Width - lblBadge.Width),
                Math.Max(0, (badgeHost.Height - lblBadge.Height) / 2));
        }
        badgeHost.Controls.Add(lblBadge);
        badgeHost.SizeChanged += (_, _) => PositionBadge();
        lblBadge.SizeChanged += (_, _) => PositionBadge();
        header.Controls.Add(lblHeader);
        header.Controls.Add(badgeHost);

        var body = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = ContentBg,
            Padding = new Padding(20, 16, 20, 12),
            AutoScroll = true
        };

        const int contentWidth = 450;
        var lblHeadline = new Label
        {
            Text = headline,
            MaximumSize = new Size(contentWidth, 0),
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = TextPrimary,
            Margin = new Padding(0, 0, 0, 12),
            UseMnemonic = false
        };
        body.Controls.Add(lblHeadline);

        if (details is { Count: > 0 })
        {
            var card = new Panel
            {
                Width = contentWidth,
                AutoSize = true,
                BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC),
                Padding = new Padding(12, 10, 12, 10),
                Margin = new Padding(0, 0, 0, 12)
            };
            card.Paint += (_, pe) =>
            {
                using var pen = new Pen(Border, 1);
                pe.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, contentWidth - 156));
            for (int i = 0; i < details.Count; i++)
            {
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                var kLbl = new Label
                {
                    Text = details[i].Label,
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                    ForeColor = TextSecondary,
                    Margin = new Padding(0, 3, 8, 3),
                    UseMnemonic = false
                };
                var vLbl = new Label
                {
                    Text = string.IsNullOrWhiteSpace(details[i].Value) ? "—" : details[i].Value,
                    MaximumSize = new Size(contentWidth - 160, 0),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = TextPrimary,
                    Margin = new Padding(0, 3, 0, 3),
                    UseMnemonic = false
                };
                table.Controls.Add(kLbl, 0, i);
                table.Controls.Add(vLbl, 1, i);
            }
            card.Controls.Add(table);
            body.Controls.Add(card);
        }

        if (!string.IsNullOrWhiteSpace(helperText))
        {
            var noteBox = new Panel
            {
                Width = contentWidth,
                AutoSize = true,
                BackColor = AppBg,
                Padding = new Padding(14, 9, 12, 9),
                Margin = new Padding(0, 0, 0, 4)
            };
            noteBox.Paint += (_, pe) =>
            {
                using var bar = new SolidBrush(badgeFg);
                pe.Graphics.FillRectangle(bar, 0, 0, 4, noteBox.Height);
            };
            var lblHelper = new Label
            {
                Text = helperText,
                MaximumSize = new Size(contentWidth - 28, 0),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.75F),
                ForeColor = TextSecondary,
                UseMnemonic = false
            };
            noteBox.Controls.Add(lblHelper);
            body.Controls.Add(noteBox);
        }

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            BackColor = Color.FromArgb(0xF8, 0xFA, 0xFC),
            Padding = new Padding(18, 10, 18, 10)
        };
        footer.Paint += (_, pe) =>
        {
            using var pen = new Pen(Border, 1);
            pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
        };

        var footerFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        var btnPrimary = new Button
        {
            Text = primaryButtonText,
            AutoSize = true,
            MinimumSize = new Size(94, 34),
            Padding = new Padding(14, 0, 14, 0),
            DialogResult = DialogResult.OK,
            Margin = new Padding(8, 0, 0, 0)
        };
        StylePrimaryButton(btnPrimary);
        footerFlow.Controls.Add(btnPrimary);

        if (!string.IsNullOrWhiteSpace(secondaryButtonText))
        {
            var btnSecondary = new Button
            {
                Text = secondaryButtonText,
                AutoSize = true,
                MinimumSize = new Size(124, 34),
                Padding = new Padding(12, 0, 12, 0),
                DialogResult = DialogResult.Yes,
                Margin = new Padding(0)
            };
            StyleSecondaryButton(btnSecondary);
            footerFlow.Controls.Add(btnSecondary);
        }

        footer.Controls.Add(footerFlow);
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);
        dlg.AcceptButton = btnPrimary;
        dlg.CancelButton = btnPrimary;

        // Compute ideal height cleanly from laid-out flow contents before showing.
        int bodyHeight = body.GetPreferredSize(new Size(490, 0)).Height;
        dlg.ClientSize = new Size(490, Math.Clamp(header.Height + bodyHeight + footer.Height + 6, 230, 520));
        PositionBadge();

        return owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
    }
}
