#nullable enable
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CRM_Revcare_;
public partial class TenantFeedbackForm : TenantEntryForm
{
    private readonly Label lblJobSummary = new()
    {
        Dock = DockStyle.Top,
        Height = 40,
        BackColor = Color.FromArgb(248, 250, 252),
        ForeColor = Color.FromArgb(51, 65, 85),
        Font = new Font("Segoe UI", 8.5F),
        Padding = new Padding(10, 4, 10, 4),
        Text = "Select a Job Order above to view customer & vehicle details.",
        TextAlign = ContentAlignment.MiddleLeft
    };

    private readonly Label[] stars = new Label[5];
    private readonly Label lblStarCaption = new()
    {
        AutoSize = true,
        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
        ForeColor = Color.FromArgb(71, 85, 105),
        Margin = new Padding(10, 8, 0, 0),
        Text = "Select a rating"
    };

    public TenantFeedbackForm()
    {
        InitializeComponent();
    }

    internal void ConfigureEnhancedFeedback()
    {
        // 1. Add interactive 5-star rating bar synced with ratingScoreInput
        if (ratingScoreInput.Parent is TableLayoutPanel layout)
        {
            var cell = layout.GetPositionFromControl(ratingScoreInput);
            if (cell.Column >= 0 && cell.Row >= 0 && stars[0] == null)
            {
                ratingScoreInput.Visible = false;
                var starHost = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    Height = 36,
                    FlowDirection = FlowDirection.LeftToRight,
                    WrapContents = false,
                    Margin = new Padding(3, 4, 3, 6),
                    BackColor = Color.White
                };
                for (int i = 0; i < 5; i++)
                {
                    int score = i + 1;
                    var s = new Label
                    {
                        Text = "☆",
                        AutoSize = false,
                        Size = new Size(30, 30),
                        Font = new Font("Segoe UI Symbol", 16F),
                        ForeColor = Color.FromArgb(148, 163, 184),
                        TextAlign = ContentAlignment.MiddleCenter,
                        Cursor = Cursors.Hand
                    };
                    s.Click += (_, _) => SetRating(score);
                    stars[i] = s;
                    starHost.Controls.Add(s);
                }
                starHost.Controls.Add(lblStarCaption);
                layout.Controls.Add(starHost, cell.Column, cell.Row);
            }
        }

        // 2. Add auto-populated job summary bar inside the form
        if (lblJobSummary.Parent == null && jobOrderIdInput.Parent is TableLayoutPanel parentLayout && parentLayout.Parent is Control host)
        {
            host.Controls.Add(lblJobSummary);
            lblJobSummary.BringToFront();
        }

        jobOrderIdInput.SelectedIndexChanged -= OnJobOrderChanged;
        jobOrderIdInput.SelectedIndexChanged += OnJobOrderChanged;
        ratingScoreInput.SelectedIndexChanged -= OnRatingComboChanged;
        ratingScoreInput.SelectedIndexChanged += OnRatingComboChanged;

        UpdateJobSummary();
        SyncStarsFromCombo();
    }

    private void OnJobOrderChanged(object? sender, EventArgs e) => UpdateJobSummary();
    private void OnRatingComboChanged(object? sender, EventArgs e) => SyncStarsFromCombo();

    private void UpdateJobSummary()
    {
        if (jobOrderIdInput.SelectedItem is TenantChoice choice && choice.Value != null)
            lblJobSummary.Text = "Selected: " + choice.Label;
        else
            lblJobSummary.Text = "Select a Job Order above to view customer & vehicle details.";
    }

    private void SetRating(int score)
    {
        if (ratingScoreInput.Items.OfType<TenantChoice>().FirstOrDefault(c => c.Value?.ToString() == score.ToString()) is TenantChoice match)
            ratingScoreInput.SelectedItem = match;
        SyncStarsFromCombo();
    }

    private void SyncStarsFromCombo()
    {
        int score = 0;
        if (ratingScoreInput.SelectedItem is TenantChoice c && c.Value != null)
            int.TryParse(c.Value.ToString(), out score);

        for (int i = 0; i < 5; i++)
        {
            if (stars[i] == null) continue;
            bool active = (i + 1) <= score;
            stars[i].Text = active ? "★" : "☆";
            stars[i].ForeColor = active ? Color.FromArgb(245, 158, 11) : Color.FromArgb(148, 163, 184);
        }

        lblStarCaption.Text = score switch
        {
            5 => "5 / 5 — Very satisfied",
            4 => "4 / 5 — Satisfied",
            3 => "3 / 5 — Neutral",
            2 => "2 / 5 — Dissatisfied",
            1 => "1 / 5 — Very dissatisfied",
            _ => "Select a rating"
        };
    }
}

