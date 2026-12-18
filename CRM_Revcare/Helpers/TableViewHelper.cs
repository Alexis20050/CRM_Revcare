#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Shared pagination, natural value sorting, and pager bar creation for DataGridView tables.
/// </summary>
internal static class TableViewHelper
{
    public const int DefaultPageSize = 25;
    public static readonly int[] PageSizeOptions = new[] { 20, 25, 50, 100 };

    /// <summary>
    /// Compares cell/field strings numerically, chronologically, or case-insensitively.
    /// </summary>
    public static int CompareValues(string? a, string? b)
    {
        bool emptyA = string.IsNullOrWhiteSpace(a);
        bool emptyB = string.IsNullOrWhiteSpace(b);
        if (emptyA && emptyB) return 0;
        if (emptyA) return 1;
        if (emptyB) return -1;

        if (TryParseNumber(a!, out decimal numA) && TryParseNumber(b!, out decimal numB))
            return numA.CompareTo(numB);

        if (DateTime.TryParse(a, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime dtA)
            && DateTime.TryParse(b, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime dtB))
            return dtA.CompareTo(dtB);

        return StringComparer.OrdinalIgnoreCase.Compare(a!.Trim(), b!.Trim());
    }

    private static bool TryParseNumber(string value, out decimal number)
    {
        string cleaned = value.Trim()
            .Replace("₱", "", StringComparison.Ordinal)
            .Replace("PHP", "", StringComparison.OrdinalIgnoreCase)
            .Replace(",", "", StringComparison.Ordinal)
            .TrimStart('#')
            .Trim();

        return decimal.TryParse(cleaned, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number);
    }

    public static List<T> SlicePage<T>(IReadOnlyList<T> items, int requestedPage, int pageSize, out int clampedPage, out int totalPages)
    {
        int size = Math.Max(1, pageSize);
        totalPages = Math.Max(1, (int)Math.Ceiling(items.Count / (double)size));
        clampedPage = Math.Clamp(requestedPage, 1, totalPages);
        return items.Skip((clampedPage - 1) * size).Take(size).ToList();
    }

    public static void ApplySortGlyphs(DataGridView grid, string? sortedColumnName, bool ascending)
    {
        foreach (DataGridViewColumn col in grid.Columns)
        {
            if (col.Name == GridRowNumbering.RowNumberColumnName || col.Name == "__key")
            {
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
                continue;
            }

            col.SortMode = DataGridViewColumnSortMode.Programmatic;
            col.HeaderCell.SortGlyphDirection = string.Equals(col.Name, sortedColumnName, StringComparison.OrdinalIgnoreCase)
                ? (ascending ? SortOrder.Ascending : SortOrder.Descending)
                : SortOrder.None;
        }
    }

    public static void UpdatePagerControls(Button first, Button prev, Label info, Button next, Button last, int currentPage, int totalPages, int totalItems, int pageSize = DefaultPageSize)
    {
        int start = totalItems == 0 ? 0 : ((currentPage - 1) * pageSize) + 1;
        int end = totalItems == 0 ? 0 : Math.Min(totalItems, currentPage * pageSize);
        info.Text = totalItems == 0
            ? $"Showing 0 of 0 records   •   Page 1 of 1"
            : $"Showing {start}–{end} of {totalItems} {(totalItems == 1 ? "record" : "records")}   •   Page {currentPage} of {totalPages}";
        first.Enabled = currentPage > 1;
        prev.Enabled = currentPage > 1;
        next.Enabled = currentPage < totalPages;
        last.Enabled = currentPage < totalPages;
    }

    public static void FitRowsToViewport(DataGridView grid, int pageSize)
    {
        if (grid.IsDisposed || !grid.IsHandleCreated) return;
        if (pageSize > 25)
        {
            if (grid.ScrollBars != ScrollBars.Both) grid.ScrollBars = ScrollBars.Both;
            grid.RowTemplate.Height = 36;
            foreach (DataGridViewRow row in grid.Rows)
                if (row.Height != 36) row.Height = 36;
            return;
        }

        if (grid.ScrollBars != ScrollBars.Horizontal)
            grid.ScrollBars = ScrollBars.Horizontal;

        int visibleRows = grid.Rows.Count;
        if (visibleRows <= 0) return;

        int available = Math.Max(180, grid.ClientSize.Height - grid.ColumnHeadersHeight - 4);
        int targetHeight = Math.Clamp(available / visibleRows, 21, 36);
        grid.RowTemplate.Height = targetHeight;
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.Height != targetHeight)
                row.Height = targetHeight;
        }
    }

    public static Panel CreatePagerBar(
        Action onFirst,
        Action onPrev,
        Action onNext,
        Action onLast,
        out Button firstBtn,
        out Button prevBtn,
        out Label infoLabel,
        out Button nextBtn,
        out Button lastBtn,
        int initialPageSize = DefaultPageSize,
        Action<int>? onPageSizeChanged = null,
        int[]? pageSizeOptions = null)
    {
        var bar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            BackColor = RevCareTheme.ContentBg,
            Padding = new Padding(12, 6, 12, 6)
        };

        var topBorder = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = RevCareTheme.Border
        };

        infoLabel = new Label
        {
            Text = "Showing 0 of 0 records   •   Page 1 of 1",
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 340,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9F),
            ForeColor = RevCareTheme.TextSecondary
        };

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = onPageSizeChanged != null ? 450 : 300,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        Button MakePageButton(string text, int width)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(width, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = RevCareTheme.ContentBg,
                ForeColor = RevCareTheme.TextPrimary,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Margin = new Padding(4, 1, 0, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = RevCareTheme.Border;
            btn.FlatAppearance.MouseOverBackColor = RevCareTheme.AltRow;
            return btn;
        }

        if (onPageSizeChanged != null)
        {
            int[] options = pageSizeOptions is { Length: > 0 } ? pageSizeOptions : PageSizeOptions;
            var pageSizeBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 112,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = RevCareTheme.TextPrimary,
                BackColor = RevCareTheme.ContentBg,
                Margin = new Padding(0, 2, 10, 0),
                Name = "pageSizeComboBox"
            };
            foreach (int opt in options)
                pageSizeBox.Items.Add($"{opt} per page");
            int idx = Array.IndexOf(options, initialPageSize);
            pageSizeBox.SelectedIndex = idx >= 0 ? idx : 0;
            pageSizeBox.SelectedIndexChanged += (_, _) =>
            {
                if (pageSizeBox.SelectedIndex >= 0 && pageSizeBox.SelectedIndex < options.Length)
                    onPageSizeChanged(options[pageSizeBox.SelectedIndex]);
            };
            rightFlow.Controls.Add(pageSizeBox);
        }

        firstBtn = MakePageButton("|< First", 66);
        prevBtn = MakePageButton("< Prev", 64);
        nextBtn = MakePageButton("Next >", 64);
        lastBtn = MakePageButton("Last >|", 66);

        firstBtn.Click += (_, _) => onFirst();
        prevBtn.Click += (_, _) => onPrev();
        nextBtn.Click += (_, _) => onNext();
        lastBtn.Click += (_, _) => onLast();

        rightFlow.Controls.AddRange(new Control[] { firstBtn, prevBtn, nextBtn, lastBtn });
        bar.Controls.Add(rightFlow);
        bar.Controls.Add(infoLabel);
        bar.Controls.Add(topBorder);
        return bar;
    }
}
