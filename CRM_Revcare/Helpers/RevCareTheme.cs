#nullable enable
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Centralized enterprise desktop theme, typography, status colors, and display formatting.
/// </summary>
internal static class RevCareTheme
{
    public static readonly Color SidebarBg = Color.FromArgb(0x14, 0x22, 0x35);
    public static readonly Color SidebarHover = Color.FromArgb(0x22, 0x35, 0x4D);
    public static readonly Color ActiveNav = Color.FromArgb(0x25, 0x63, 0xEB);
    public static readonly Color Primary = Color.FromArgb(0x25, 0x63, 0xEB);
    public static readonly Color PrimaryHover = Color.FromArgb(0x1D, 0x4E, 0xD8);
    public static readonly Color AppBg = Color.FromArgb(0xF5, 0xF7, 0xFA);
    public static readonly Color ContentBg = Color.FromArgb(0xFF, 0xFF, 0xFF);
    public static readonly Color TextPrimary = Color.FromArgb(0x1E, 0x29, 0x3B);
    public static readonly Color TextSecondary = Color.FromArgb(0x64, 0x74, 0x8B);
    public static readonly Color Border = Color.FromArgb(0xDC, 0xE3, 0xEB);
    public static readonly Color GridHeader = Color.FromArgb(0xED, 0xF2, 0xF7);
    public static readonly Color AltRow = Color.FromArgb(0xF8, 0xFA, 0xFC);
    public static readonly Color SelectedRow = Color.FromArgb(0xDB, 0xEA, 0xFE);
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
}
