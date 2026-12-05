#nullable enable
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class TenantRecordDetailsDialogForm : Form
{
    public TenantRecordDetailsDialogForm()
    {
        InitializeComponent();
        RevCareTheme.StyleEnterpriseGrid(fieldsGrid);
        RevCareTheme.StylePrimaryButton(closeButton);
        fieldsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        titleLabel.UseMnemonic = false;
    }

    public void BindDetails(
        string title,
        string subtitle,
        IEnumerable<(string Field, string Value)> items,
        string fullNotes = "")
    {
        Text = $"RevCare Auto Hub CRM — {title}";
        titleLabel.Text = title;
        subtitleLabel.Text = subtitle;

        fieldsGrid.Rows.Clear();
        foreach (var (field, value) in items)
        {
            fieldsGrid.Rows.Add(field, string.IsNullOrWhiteSpace(value) ? "Not recorded" : value);
        }

        notesGroup.Visible = !string.IsNullOrWhiteSpace(fullNotes);
        fullNotesBox.Text = fullNotes ?? "";
    }
}
