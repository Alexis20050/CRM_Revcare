#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class ManageAppointmentsControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly DataGridView grid = new();
    private readonly ComboBox cmbStatusFilter = new();
    private readonly ComboBox cmbDateFilter = new();
    private readonly TextBox txtSearch = new();
    private readonly ComboBox cmbCustomer = new();
    private readonly ComboBox cmbVehicle = new();
    private readonly ComboBox cmbServicePreset = new();
    private readonly DateTimePicker dtpStart = new();
    private readonly ComboBox cmbStartTime = new();
    private readonly TextBox txtService = new();
    private readonly TextBox txtNotes = new();
    private readonly SplitContainer split = new();
    private readonly Button btnConfirm = new();
    private readonly Button btnReschedule = new();
    private readonly Button btnCheckIn = new();
    private readonly Button btnCancelAppt = new();
    private readonly Button btnToggleDrawer = new();
    private readonly Label lblFooterCount = new();
    private readonly ComboBox cmbPageSize = new();
    private readonly Button btnFirst = new();
    private readonly Button btnPrev = new();
    private readonly Button btnNext = new();
    private readonly Button btnLast = new();
    private readonly Label[] kpiValues = new Label[5];
    private readonly Label[] kpiSubs = new Label[5];

    private List<AppointmentItem> allItems = [];
    private List<AppointmentRow> filteredRows = [];
    private List<AppointmentRow> displayedRows = [];
    private int currentPage = 1;
    private int pageSize = 25;
    private Dictionary<int, string> branchNamesById = [];
    private List<string> catalogServices = [];
    private bool customerSearchAttached;
    private bool suppressFilterReload;

    public ManageAppointmentsControl(TenantApiClient api)
    {
        this.api = api;
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Font = new Font("Segoe UI", 9F);
        Padding = new Padding(14, 10, 14, 12);

        // 1. Top 5-Card Interactive KPI Strip
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 78,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = PageBg,
            Margin = new Padding(0),
            Padding = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 5; i++)
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));

        (string Title, string StatusKey, Color Accent, string SubDefault)[] kpiDefs =
        [
            ("Total Appointments", "All", Color.FromArgb(30, 58, 95), "All active bookings"),
            ("Scheduled", "Scheduled", Color.FromArgb(217, 119, 6), "Awaiting confirmation"),
            ("Confirmed", "Confirmed", Color.FromArgb(37, 99, 235), "Confirmed arrival slots"),
            ("Checked-In", "Checked-In", Color.FromArgb(124, 58, 237), "Converted to Job Order"),
            ("Completed", "Completed", Color.FromArgb(22, 163, 74), "Finished workshop visits")
        ];

        for (int i = 0; i < kpiDefs.Length; i++)
        {
            var def = kpiDefs[i];
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(i == 0 ? 0 : 4, 0, i == 4 ? 0 : 4, 0),
                Cursor = Cursors.Hand
            };
            card.Paint += DrawBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = def.Accent, Cursor = Cursors.Hand };
            var lblTitle = new Label
            {
                Text = def.Title,
                Location = new Point(12, 8),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            kpiValues[i] = new Label
            {
                Text = "0",
                Location = new Point(12, 24),
                AutoSize = true,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            kpiSubs[i] = new Label
            {
                Text = def.SubDefault,
                Location = new Point(12, 49),
                AutoSize = true,
                Font = new Font("Segoe UI", 7.75F),
                ForeColor = def.Accent,
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };

            void FilterToCard(object? s, EventArgs e)
            {
                int idx = cmbStatusFilter.Items.IndexOf(def.StatusKey);
                if (idx >= 0) cmbStatusFilter.SelectedIndex = idx;
            }
            card.Click += FilterToCard;
            stripe.Click += FilterToCard;
            lblTitle.Click += FilterToCard;
            kpiValues[i].Click += FilterToCard;
            kpiSubs[i].Click += FilterToCard;

            card.Controls.AddRange([lblTitle, kpiValues[i], kpiSubs[i], stripe]);
            kpiRow.Controls.Add(card, i, 0);
        }

        // 2. Action & Filter Toolbar Card (wraps cleanly at narrower widths)
        var topBarCard = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, 50),
            BackColor = Color.White,
            Padding = new Padding(10, 8, 10, 8)
        };
        topBarCard.Paint += DrawBorder;

        var topBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            WrapContents = true,
            Margin = new Padding(0)
        };

        txtSearch.Width = 195;
        txtSearch.PlaceholderText = "Search APT #, customer, plate...";
        txtSearch.Margin = new Padding(0, 3, 8, 0);
        txtSearch.TextChanged += (_, _) => ApplyFilter(resetPage: true);

        cmbDateFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbDateFilter.Width = 108;
        cmbDateFilter.Margin = new Padding(0, 3, 8, 0);
        cmbDateFilter.Items.AddRange(["All Dates", "Today", "Upcoming", "Overdue", "Past"]);
        cmbDateFilter.SelectedIndex = 0;
        cmbDateFilter.SelectedIndexChanged += (_, _) => ApplyFilter(resetPage: true);

        cmbStatusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbStatusFilter.Width = 118;
        cmbStatusFilter.Margin = new Padding(0, 3, 10, 0);
        cmbStatusFilter.Items.AddRange(["All", "Scheduled", "Confirmed", "Checked-In", "Completed", "Cancelled"]);
        cmbStatusFilter.SelectedIndex = 0;
        cmbStatusFilter.SelectedIndexChanged += (_, _) =>
        {
            if (!suppressFilterReload) ApplyFilter(resetPage: true);
        };

        btnConfirm.Text = "Confirm";
        btnConfirm.Size = new Size(84, 30);
        StyleColoredActionButton(btnConfirm, Color.FromArgb(22, 163, 74), Color.White);

        btnReschedule.Text = "Reschedule";
        btnReschedule.Size = new Size(96, 30);
        RevCareTheme.StyleSecondaryButton(btnReschedule);
        btnReschedule.Height = 30;

        btnCheckIn.Text = "Check-In → Job Order";
        btnCheckIn.Size = new Size(158, 30);
        StyleColoredActionButton(btnCheckIn, RevCareTheme.Primary, Color.White);

        btnCancelAppt.Text = "Cancel Appt";
        btnCancelAppt.Size = new Size(98, 30);
        RevCareTheme.StyleDangerButton(btnCancelAppt);
        btnCancelAppt.Height = 30;

        var btnRefresh = new Button { Text = "Refresh", Size = new Size(76, 30) };
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        btnRefresh.Height = 30;

        btnToggleDrawer.Text = "Hide Form";
        btnToggleDrawer.Size = new Size(92, 30);
        RevCareTheme.StyleSecondaryButton(btnToggleDrawer);
        btnToggleDrawer.Height = 30;
        btnToggleDrawer.Click += (_, _) =>
        {
            split.Panel2Collapsed = !split.Panel2Collapsed;
            btnToggleDrawer.Text = split.Panel2Collapsed ? "+ New Appt" : "Hide Form";
        };

        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnConfirm.Click += async (_, _) => await UpdateStatusAsync("Confirmed");
        btnReschedule.Click += async (_, _) => await ShowRescheduleDialogAsync();
        btnCheckIn.Click += async (_, _) => await ConvertToJobOrderAsync();
        btnCancelAppt.Click += async (_, _) => await CancelSelectedAppointmentAsync();

        foreach (var b in new[] { btnConfirm, btnReschedule, btnCheckIn, btnCancelAppt, btnRefresh, btnToggleDrawer })
            b.Margin = new Padding(0, 1, 6, 0);

        topBar.Controls.AddRange([
            txtSearch,
            new Label { Text = "When:", AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, Margin = new Padding(0, 7, 4, 0) },
            cmbDateFilter,
            new Label { Text = "Status:", AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, Margin = new Padding(0, 7, 4, 0) },
            cmbStatusFilter,
            btnConfirm,
            btnReschedule,
            btnCheckIn,
            btnCancelAppt,
            btnRefresh,
            btnToggleDrawer
        ]);
        topBarCard.Controls.Add(topBar);

        var topSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = PageBg };

        // 3. Main Split: Left Full Styled Grid Card + Right Collapsible Booking Card
        split.Dock = DockStyle.Fill;
        split.BackColor = PageBg;
        split.SplitterWidth = 10;
        bool splitInit = false;
        void EnsureSplitWidth()
        {
            if (split.Panel2Collapsed || split.Width < 560) return;
            split.Panel1MinSize = 360;
            split.Panel2MinSize = 305;
            if (!splitInit)
            {
                split.SplitterDistance = Math.Max(360, split.Width - 325);
                splitInit = true;
            }
        }
        split.HandleCreated += (_, _) => EnsureSplitWidth();
        split.SizeChanged += (_, _) => EnsureSplitWidth();

        var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        gridCard.Paint += DrawBorder;

        var gridHeader = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(12, 0, 12, 0) };
        gridHeader.Controls.Add(new Label
        {
            Text = "Service Appointments Schedule",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            UseMnemonic = false
        });
        gridHeader.Controls.Add(new Label
        {
            Text = "Actionable slots shown first  •  Double-click row for details / reschedule",
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8F),
            UseMnemonic = false
        });

        var gridFooter = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(12, 0, 10, 0) };
        gridFooter.Paint += (_, pe) => { using var p = new Pen(CardBorder, 1); pe.Graphics.DrawLine(p, 0, 0, gridFooter.Width, 0); };
        lblFooterCount.Dock = DockStyle.Fill;
        lblFooterCount.TextAlign = ContentAlignment.MiddleLeft;
        lblFooterCount.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        lblFooterCount.ForeColor = Color.FromArgb(100, 116, 139);
        lblFooterCount.Text = "Showing 0 of 0 appointments • Page 1 of 1";

        var pagerRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Color.Transparent
        };

        cmbPageSize.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbPageSize.Width = 102;
        cmbPageSize.Font = new Font("Segoe UI", 8.25F);
        cmbPageSize.Margin = new Padding(0, 1, 8, 0);
        cmbPageSize.Items.AddRange(["15 per page", "25 per page", "50 per page", "100 per page"]);
        cmbPageSize.SelectedIndex = 1;
        cmbPageSize.SelectedIndexChanged += (_, _) =>
        {
            pageSize = cmbPageSize.SelectedIndex switch
            {
                0 => 15,
                2 => 50,
                3 => 100,
                _ => 25
            };
            currentPage = 1;
            RenderCurrentPage(SelectedAppointmentItem?.AppointmentId);
        };

        StylePagerButton(btnFirst, "|< First", 64);
        StylePagerButton(btnPrev, "< Prev", 58);
        StylePagerButton(btnNext, "Next >", 58);
        StylePagerButton(btnLast, "Last >|", 64);
        btnLast.Margin = new Padding(0);

        btnFirst.Click += (_, _) => { currentPage = 1; RenderCurrentPage(); };
        btnPrev.Click += (_, _) => { if (currentPage > 1) { currentPage--; RenderCurrentPage(); } };
        btnNext.Click += (_, _) =>
        {
            int totalPages = Math.Max(1, (int)Math.Ceiling(filteredRows.Count / (double)pageSize));
            if (currentPage < totalPages) { currentPage++; RenderCurrentPage(); }
        };
        btnLast.Click += (_, _) =>
        {
            currentPage = Math.Max(1, (int)Math.Ceiling(filteredRows.Count / (double)pageSize));
            RenderCurrentPage();
        };

        pagerRight.Controls.AddRange([cmbPageSize, btnFirst, btnPrev, btnNext, btnLast]);
        gridFooter.Controls.Add(lblFooterCount);
        gridFooter.Controls.Add(pagerRight);

        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Color.FromArgb(234, 239, 245);
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(241, 245, 249);
        grid.ColumnHeadersHeight = 34;
        grid.RowTemplate.Height = 32;
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 255);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        grid.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);

        grid.SelectionChanged += (_, _) => SyncActionButtons();
        grid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0) await InspectOrRescheduleSelectedAsync();
        };
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.CellStyle == null) return;
            string colName = grid.Columns[e.ColumnIndex].Name;
            if (colName == "Status")
            {
                string st = e.Value?.ToString() ?? "";
                (Color bg, Color fg) = st switch
                {
                    "Scheduled" => (Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14)),
                    "Confirmed" => (Color.FromArgb(219, 234, 254), Color.FromArgb(29, 78, 216)),
                    "Checked-In" => (Color.FromArgb(237, 233, 254), Color.FromArgb(109, 40, 217)),
                    "Completed" => (Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61)),
                    "Cancelled" => (Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28)),
                    _ => (Color.White, RevCareTheme.TextPrimary)
                };
                e.CellStyle.BackColor = bg;
                e.CellStyle.ForeColor = fg;
                e.CellStyle.SelectionBackColor = bg;
                e.CellStyle.SelectionForeColor = fg;
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            else if (colName is "ApptNo" or "JobOrder")
            {
                e.CellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
                if (colName == "JobOrder" && e.Value?.ToString() != "—")
                    e.CellStyle.ForeColor = Color.FromArgb(37, 99, 235);
            }
        };

        gridCard.Controls.Add(grid);
        gridCard.Controls.Add(gridFooter);
        gridCard.Controls.Add(gridHeader);
        split.Panel1.Controls.Add(gridCard);

        // 4. Right Booking Card
        var rightCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        rightCard.Paint += DrawBorder;
        var rightHdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(12, 0, 12, 0) };
        rightHdr.Controls.Add(new Label
        {
            Text = "Schedule New Appointment",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            UseMnemonic = false
        });

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14, 10, 14, 12), AutoScroll = true };
        var formLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        formLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        int fRow = 0;
        void AddFieldLabel(string text, int topPad = 6)
        {
            formLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            formLayout.Controls.Add(new Label
            {
                Text = text,
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                Margin = new Padding(0, topPad, 0, 3)
            }, 0, fRow++);
        }

        void AddFieldControl(Control ctl, int height = 28)
        {
            ctl.Dock = DockStyle.Fill;
            ctl.Margin = new Padding(0, 0, 0, 6);
            formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, height + 6));
            formLayout.Controls.Add(ctl, 0, fRow++);
        }

        AddFieldLabel("Customer *", 0);
        var custHost = new TableLayoutPanel { ColumnCount = 1, RowCount = 1, Margin = new Padding(0) };
        custHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        cmbCustomer.Dock = DockStyle.Fill;
        cmbCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbCustomer.SelectedIndexChanged += async (_, _) => await LoadVehiclesForCustomerAsync();
        custHost.Controls.Add(cmbCustomer, 0, 0);
        AddFieldControl(custHost, 30);

        AddFieldLabel("Vehicle *");
        cmbVehicle.DropDownStyle = ComboBoxStyle.DropDownList;
        AddFieldControl(cmbVehicle, 26);

        AddFieldLabel("Scheduled Date & Time *");
        var dtPair = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        dtPair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
        dtPair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
        dtpStart.Dock = DockStyle.Fill;
        dtpStart.Format = DateTimePickerFormat.Custom;
        dtpStart.CustomFormat = "MMM dd, yyyy";
        dtpStart.MinDate = DateTime.Today;
        dtpStart.Value = DateTime.Today.AddDays(1);
        dtpStart.Margin = new Padding(0, 0, 6, 0);
        dtpStart.ValueChanged += (_, _) => RefreshBookingTimeSlots();
        cmbStartTime.Dock = DockStyle.Fill;
        cmbStartTime.Margin = new Padding(0);
        RefreshBookingTimeSlots();
        dtPair.Controls.Add(dtpStart, 0, 0);
        dtPair.Controls.Add(cmbStartTime, 1, 0);
        AddFieldControl(dtPair, 28);

        AddFieldLabel("Quick-Pick Workshop Service");
        cmbServicePreset.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbServicePreset.Items.Add("(Select service to fill below...)");
        cmbServicePreset.SelectedIndex = 0;
        cmbServicePreset.SelectedIndexChanged += (_, _) =>
        {
            if (cmbServicePreset.SelectedIndex <= 0) return;
            string picked = cmbServicePreset.SelectedItem?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(picked)) return;
            if (string.IsNullOrWhiteSpace(txtService.Text))
                txtService.Text = picked;
            else if (!txtService.Text.Contains(picked, StringComparison.OrdinalIgnoreCase))
                txtService.Text = $"{txtService.Text.Trim()} + {picked}";
        };
        AddFieldControl(cmbServicePreset, 26);

        AddFieldLabel("Requested Service Summary *");
        txtService.PlaceholderText = "e.g., Oil and filter change + Brake inspection";
        AddFieldControl(txtService, 26);

        AddFieldLabel("Notes / Customer Concerns");
        txtNotes.Multiline = true;
        txtNotes.ScrollBars = ScrollBars.Vertical;
        txtNotes.PlaceholderText = "Optional bay preference, symptoms, or parts note...";
        AddFieldControl(txtNotes, 62);

        var btnBook = new Button { Text = "Schedule Appointment" };
        RevCareTheme.StylePrimaryButton(btnBook);
        btnBook.Margin = new Padding(0, 6, 0, 0);
        btnBook.Dock = DockStyle.Fill;
        btnBook.Click += async (_, _) => await BookAsync();
        formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        formLayout.Controls.Add(btnBook, 0, fRow++);

        right.Controls.Add(formLayout);

        rightCard.Controls.Add(right);
        rightCard.Controls.Add(rightHdr);
        split.Panel2.Controls.Add(rightCard);

        Controls.Add(split);
        Controls.Add(topSpacer);
        Controls.Add(topBarCard);
        Controls.Add(kpiRow);
        SyncActionButtons();
    }

    private static void DrawBorder(object? sender, PaintEventArgs e)
    {
        if (sender is not Control c) return;
        using var pen = new Pen(CardBorder, 1);
        e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
    }

    private static void StyleColoredActionButton(Button btn, Color bg, Color fg)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        btn.UseMnemonic = false;
        void Sync()
        {
            if (btn.Enabled)
            {
                btn.BackColor = bg;
                btn.ForeColor = fg;
                btn.FlatAppearance.BorderSize = 0;
                btn.Cursor = Cursors.Hand;
            }
            else
            {
                btn.BackColor = Color.FromArgb(241, 245, 249);
                btn.ForeColor = Color.FromArgb(148, 163, 184);
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
                btn.Cursor = Cursors.Default;
            }
        }
        Sync();
        btn.EnabledChanged += (_, _) => Sync();
    }

    public async Task LoadAsync()
    {
        if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
        {
            if (api.HasModule("Branching") && branchNamesById.Count == 0)
            {
                var branches = await api.Send("GET", "crm/branches") as JsonArray;
                if (branches != null)
                {
                    branchNamesById = branches.OfType<JsonObject>()
                        .Where(b => b["branchId"] != null)
                        .ToDictionary(
                            b => b["branchId"]!.GetValue<int>(),
                            b => b["branchCode"]?.ToString() ?? $"BR-{b["branchId"]}");
                }
            }
            await LoadServicePresetsAsync();
            await LoadCustomersAsync();
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                MessageBox.Show(FindForm(), ex.Message, "Appointments Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task LoadServicePresetsAsync()
    {
        if (catalogServices.Count > 0) return;
        if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
        {
            var arr = await api.Send("GET", "crm/services") as JsonArray;
            if (arr != null && !IsDisposed)
            {
                catalogServices = arr.OfType<JsonObject>()
                    .Where(s => s["isActive"]?.GetValue<bool>() != false)
                    .Select(s => s["name"]?.ToString() ?? "")
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n)
                    .ToList();
            }
        }
        catch { }

        if (IsDisposed) return;
        cmbServicePreset.Items.Clear();
        cmbServicePreset.Items.Add("(Select service to fill below...)");
        foreach (var s in catalogServices)
            cmbServicePreset.Items.Add(s);
        cmbServicePreset.SelectedIndex = 0;
    }

    private async Task LoadCustomersAsync()
    {
        var arr = await api.Send("GET", "crm/customers") as JsonArray;
        if (arr == null || IsDisposed) return;
        var choices = new List<TenantChoice>();
        foreach (var c in arr.OfType<JsonObject>())
        {
            if (c["isActive"]?.GetValue<bool>() == false) continue;
            int id = c["customerId"]?.GetValue<int>() ?? 0;
            string name = c["fullName"]?.ToString() ?? $"{c["firstName"]} {c["lastName"]}".Trim();
            choices.Add(new TenantChoice(name, JsonValue.Create(id)));
        }
        cmbCustomer.DataSource = null;
        cmbCustomer.DataSource = choices;
        cmbCustomer.DisplayMember = "Label";
        if (choices.Count > 0) cmbCustomer.SelectedIndex = 0;

        var ownerForm = FindForm();
        if (!customerSearchAttached && choices.Count > 0 && ownerForm != null)
        {
            SearchableComboBoxHelper.Attach(ownerForm, cmbCustomer, choices, "Search or select customer...");
            customerSearchAttached = true;
        }
    }

    private int? SelectedCustomerId =>
        cmbCustomer.SelectedItem is TenantChoice tc && int.TryParse(tc.Value?.ToString(), out int id) ? id : null;

    private async Task LoadVehiclesForCustomerAsync()
    {
        if (SelectedCustomerId is not int custId) return;
        if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
        {
            var arr = await api.Send("GET", $"crm/vehicles?customerId={custId}") as JsonArray;
            if (arr == null || IsDisposed) return;
            cmbVehicle.Items.Clear();
            foreach (var v in arr.OfType<JsonObject>())
            {
                int id = v["vehicleId"]?.GetValue<int>() ?? 0;
                string label = $"{v["plateNumber"]} - {v["make"]} {v["model"]}".Trim(' ', '-');
                cmbVehicle.Items.Add(new ComboItem(id, label));
            }
            if (cmbVehicle.Items.Count > 0) cmbVehicle.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                MessageBox.Show(FindForm(), ex.Message, "Vehicle Load Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task LoadAppointmentsAsync()
    {
        // Always load all active appointments so KPI cards stay accurate across filter switches
        var arr = await api.Send("GET", "crm/appointments?status=All") as JsonArray;
        if (arr == null || IsDisposed) return;

        allItems = arr.OfType<JsonObject>().Select(a =>
        {
            int id = a["appointmentId"]?.GetValue<int>() ?? 0;
            int? bid = a["branchId"]?.GetValue<int?>();
            string branchLabel = bid.HasValue ? branchNamesById.GetValueOrDefault(bid.Value, $"BR-{bid.Value}") : "MAIN";
            DateTime startLocal = a["scheduledStartUtc"] != null && DateTime.TryParse(a["scheduledStartUtc"]!.ToString(), out var parsed)
                ? parsed.ToLocalTime()
                : DateTime.Now;
            int? jobId = a["convertedJobOrderId"]?.GetValue<int?>();
            return new AppointmentItem(
                id,
                a["customerNameSnapshot"]?.ToString() ?? "",
                a["vehicleDetailsSnapshot"]?.ToString() ?? "",
                a["serviceSummary"]?.ToString() ?? "",
                startLocal,
                branchLabel,
                a["status"]?.ToString() ?? "Scheduled",
                jobId,
                a["notes"]?.ToString() ?? "",
                a["assignedAdvisor"]?.ToString() ?? "");
        }).ToList();

        UpdateKpis();
        RefreshBookingTimeSlots();
        ApplyFilter();
    }

    private void UpdateKpis()
    {
        int total = allItems.Count;
        int scheduled = allItems.Count(x => x.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase));
        int confirmed = allItems.Count(x => x.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase));
        int checkedIn = allItems.Count(x => x.Status.Equals("Checked-In", StringComparison.OrdinalIgnoreCase));
        int completed = allItems.Count(x => x.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase));
        int todayCount = allItems.Count(x => x.ScheduledLocal.Date == DateTime.Today && !x.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase));

        kpiValues[0].Text = total.ToString("N0");
        kpiSubs[0].Text = todayCount > 0 ? $"{todayCount} scheduled today" : "Click to show all";
        kpiValues[1].Text = scheduled.ToString("N0");
        kpiValues[2].Text = confirmed.ToString("N0");
        kpiValues[3].Text = checkedIn.ToString("N0");
        kpiValues[4].Text = completed.ToString("N0");
    }

    private void ApplyFilter(bool resetPage = false)
    {
        if (resetPage)
            currentPage = 1;

        string q = txtSearch.Text.Trim();
        string statusFilter = cmbStatusFilter.SelectedItem?.ToString() ?? "All";
        string dateFilter = cmbDateFilter.SelectedItem?.ToString() ?? "All Dates";
        DateTime today = DateTime.Today;

        IEnumerable<AppointmentItem> query = allItems;

        if (!string.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase))
            query = query.Where(r => r.Status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase));

        query = dateFilter switch
        {
            "Today" => query.Where(r => r.ScheduledLocal.Date == today),
            "Upcoming" => query.Where(r => r.ScheduledLocal.Date >= today && !r.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase) && !r.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)),
            "Overdue" => query.Where(r => r.ScheduledLocal < DateTime.Now && (r.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase) || r.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))),
            "Past" => query.Where(r => r.ScheduledLocal.Date < today),
            _ => query
        };

        if (!string.IsNullOrEmpty(q))
        {
            query = query.Where(r =>
                $"APT-{r.AppointmentId:D5}".Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.AppointmentId.ToString().Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.Customer.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.Vehicle.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.Service.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.Status.Contains(q, StringComparison.OrdinalIgnoreCase)
                || (r.JobOrderId.HasValue && $"JO-{r.JobOrderId.Value:D5}".Contains(q, StringComparison.OrdinalIgnoreCase)));
        }

        var filteredItems = query.ToList();
        filteredRows = filteredItems.Select(r => new AppointmentRow(
            r.AppointmentId,
            $"APT-{r.AppointmentId:D5}",
            r.Customer,
            r.Vehicle,
            r.Service,
            r.ScheduledLocal.ToString("MMM dd, yyyy  h:mm tt"),
            r.Branch,
            r.Status,
            r.JobOrderId.HasValue ? $"JO-{r.JobOrderId.Value:D5}" : "—"
        )).ToList();

        RenderCurrentPage(SelectedAppointmentItem?.AppointmentId);
    }

    private void RenderCurrentPage(int? preserveSelectedId = null)
    {
        int total = filteredRows.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (currentPage > totalPages) currentPage = totalPages;
        if (currentPage < 1) currentPage = 1;

        int skip = (currentPage - 1) * pageSize;
        displayedRows = filteredRows.Skip(skip).Take(pageSize).ToList();

        grid.DataSource = displayedRows;
        ConfigureColumns();

        if (preserveSelectedId.HasValue)
        {
            for (int i = 0; i < displayedRows.Count; i++)
            {
                if (displayedRows[i].AppointmentId == preserveSelectedId.Value)
                {
                    grid.ClearSelection();
                    grid.Rows[i].Selected = true;
                    if (grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible) is { } firstCol)
                        grid.CurrentCell = grid.Rows[i].Cells[firstCol.Index];
                    break;
                }
            }
        }

        if (total == 0)
        {
            lblFooterCount.Text = $"Showing 0 of {allItems.Count:N0} appointments • Page 1 of 1";
        }
        else
        {
            int start = skip + 1;
            int end = skip + displayedRows.Count;
            string filterNote = total < allItems.Count ? $" (filtered from {allItems.Count:N0})" : "";
            lblFooterCount.Text = $"Showing {start:N0}–{end:N0} of {total:N0} appointments{filterNote} • Page {currentPage} of {totalPages}";
        }

        btnFirst.Enabled = currentPage > 1;
        btnPrev.Enabled = currentPage > 1;
        btnNext.Enabled = currentPage < totalPages;
        btnLast.Enabled = currentPage < totalPages;
        SyncActionButtons();
    }

    private static void StylePagerButton(Button btn, string text, int width)
    {
        btn.Text = text;
        btn.Size = new Size(width, 25);
        RevCareTheme.StyleSecondaryButton(btn);
        btn.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        btn.Margin = new Padding(0, 0, 4, 0);
    }

    private void ConfigureColumns()
    {
        if (grid.Columns["AppointmentId"] is { } rawId) rawId.Visible = false;
        if (grid.Columns["ApptNo"] is { } cAppt) { cAppt.HeaderText = "Appt #"; cAppt.FillWeight = 11; }
        if (grid.Columns["Customer"] is { } cCust) { cCust.HeaderText = "Customer"; cCust.FillWeight = 18; }
        if (grid.Columns["Vehicle"] is { } cVeh) { cVeh.HeaderText = "Vehicle"; cVeh.FillWeight = 22; }
        if (grid.Columns["Service"] is { } cSvc) { cSvc.HeaderText = "Requested Service"; cSvc.FillWeight = 23; }
        if (grid.Columns["Scheduled"] is { } cSch) { cSch.HeaderText = "Scheduled Slot"; cSch.FillWeight = 17; }
        if (grid.Columns["Branch"] is { } cBr)
        {
            cBr.Visible = api.HasModule("Branching");
            cBr.HeaderText = "Branch";
            cBr.FillWeight = 9;
        }
        if (grid.Columns["Status"] is { } cSt) { cSt.HeaderText = "Status"; cSt.FillWeight = 12; }
        if (grid.Columns["JobOrder"] is { } cJo) { cJo.HeaderText = "Job Order"; cJo.FillWeight = 11; }
    }

    private AppointmentItem? SelectedAppointmentItem
    {
        get
        {
            if (grid.CurrentRow?.DataBoundItem is not AppointmentRow row) return null;
            return allItems.FirstOrDefault(x => x.AppointmentId == row.AppointmentId);
        }
    }

    private void SyncActionButtons()
    {
        var item = SelectedAppointmentItem;
        string st = item?.Status ?? "";
        bool isScheduled = st.Equals("Scheduled", StringComparison.OrdinalIgnoreCase);
        bool isConfirmed = st.Equals("Confirmed", StringComparison.OrdinalIgnoreCase);
        bool actionable = isScheduled || isConfirmed;

        btnConfirm.Enabled = item != null && isScheduled;
        btnReschedule.Enabled = item != null && actionable;
        btnCheckIn.Enabled = item != null && actionable && !item.JobOrderId.HasValue;
        btnCancelAppt.Enabled = item != null && actionable;
    }

    private async Task BookAsync()
    {
        if (SelectedCustomerId is not int custId || cmbVehicle.SelectedItem is not ComboItem veh)
        {
            MessageBox.Show(FindForm(), "Select both a customer and a registered vehicle.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string svc = txtService.Text.Trim();
        if (string.IsNullOrWhiteSpace(svc) && cmbServicePreset.SelectedIndex > 0)
            svc = cmbServicePreset.SelectedItem?.ToString() ?? "";
        if (string.IsNullOrWhiteSpace(svc))
        {
            MessageBox.Show(FindForm(), "Enter or select a requested service before scheduling.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtService.Focus();
            return;
        }

        if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
        {
            DateTime scheduledLocal = CombineDateAndTime(dtpStart.Value.Date, cmbStartTime);
            var body = new JsonObject
            {
                ["customerId"] = custId,
                ["vehicleId"] = veh.Id,
                ["serviceSummary"] = svc,
                ["scheduledStartUtc"] = scheduledLocal.ToUniversalTime().ToString("O"),
                ["notes"] = txtNotes.Text.Trim()
            };
            await api.Send("POST", "crm/appointments", body);
            txtService.Text = "";
            txtNotes.Text = "";
            if (cmbServicePreset.Items.Count > 0) cmbServicePreset.SelectedIndex = 0;

            suppressFilterReload = true;
            cmbStatusFilter.SelectedIndex = 0;
            suppressFilterReload = false;
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), ex.Message, "Appointment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task UpdateStatusAsync(string status)
    {
        var item = SelectedAppointmentItem;
        if (item == null) return;
        if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
        {
            await api.Send("PUT", $"crm/appointments/{item.AppointmentId}", new JsonObject { ["status"] = status });
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), ex.Message, "Appointment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task CancelSelectedAppointmentAsync()
    {
        var item = SelectedAppointmentItem;
        if (item == null) return;
        var confirm = MessageBox.Show(
            FindForm(),
            $"Cancel appointment APT-{item.AppointmentId:D5} for {item.Customer} ({item.Vehicle})?",
            "Confirm Cancellation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;
        await UpdateStatusAsync("Cancelled");
    }

    private async Task ConvertToJobOrderAsync()
    {
        var item = SelectedAppointmentItem;
        if (item == null) return;
        if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
        {
            var res = await api.Send("POST", $"crm/appointments/{item.AppointmentId}/convert");
            int? jobId = res?["jobOrderId"]?.GetValue<int?>();
            MessageBox.Show(
                FindForm(),
                $"Checked in APT-{item.AppointmentId:D5} ({item.Customer}) and created Job Order JO-{(jobId ?? 0):D5} in Queue.",
                "Appointment Checked-In",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(FindForm(), ex.Message, "Check-In Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task InspectOrRescheduleSelectedAsync()
    {
        var item = SelectedAppointmentItem;
        if (item == null) return;

        bool canEdit = item.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase)
            || item.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase);
        if (canEdit)
        {
            await ShowRescheduleDialogAsync();
            return;
        }

        string joText = item.JobOrderId.HasValue ? $"JO-{item.JobOrderId.Value:D5}" : "None";
        string notesText = string.IsNullOrWhiteSpace(item.Notes) ? "—" : item.Notes;
        string advisorText = string.IsNullOrWhiteSpace(item.Advisor) ? "—" : item.Advisor;
        MessageBox.Show(
            FindForm(),
            $"Appointment: APT-{item.AppointmentId:D5}  [{item.Status.ToUpperInvariant()}]\n" +
            $"Customer: {item.Customer}\n" +
            $"Vehicle: {item.Vehicle}\n" +
            $"Scheduled Slot: {item.ScheduledLocal:MMM dd, yyyy h:mm tt}\n" +
            $"Requested Service: {item.Service}\n" +
            $"Linked Job Order: {joText}\n" +
            $"Advisor: {advisorText}\n" +
            $"Notes: {notesText}",
            $"Appointment Details — APT-{item.AppointmentId:D5}",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private async Task ShowRescheduleDialogAsync()
    {
        var item = SelectedAppointmentItem;
        if (item == null) return;

        using var dlg = new Form
        {
            Text = $"Reschedule / Edit Appointment — APT-{item.AppointmentId:D5}",
            ClientSize = new Size(480, 390),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.25F)
        };

        var hdr = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = NavyHeader, Padding = new Padding(18, 8, 18, 8) };
        hdr.Controls.Add(new Label
        {
            Text = $"APT-{item.AppointmentId:D5} — {item.Customer}",
            Location = new Point(18, 8),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            UseMnemonic = false
        });
        hdr.Controls.Add(new Label
        {
            Text = $"{item.Vehicle}  •  Current Status: {item.Status}",
            Location = new Point(19, 32),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(18, 16, 18, 10), BackColor = Color.White };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        static Label MakeLbl(string t) => new() { Text = t, AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), UseMnemonic = false };

        var dtRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 4, 0, 4) };
        dtRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56F));
        dtRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44F));
        var dtpEdit = new DateTimePicker
        {
            Dock = DockStyle.Fill,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "MMM dd, yyyy",
            Value = item.ScheduledLocal.Date,
            Margin = new Padding(0, 0, 6, 0)
        };
        var cmbEditTime = new ComboBox { Dock = DockStyle.Fill, Margin = new Padding(0) };
        PopulateTimeSlots(cmbEditTime, item.ScheduledLocal.TimeOfDay, allItems, item.AppointmentId, dtpEdit.Value.Date);
        dtpEdit.ValueChanged += (_, _) =>
        {
            var curTime = cmbEditTime.SelectedItem is TimeSlotItem s ? s.Time : item.ScheduledLocal.TimeOfDay;
            PopulateTimeSlots(cmbEditTime, curTime, allItems, item.AppointmentId, dtpEdit.Value.Date);
        };
        dtRow.Controls.Add(dtpEdit, 0, 0);
        dtRow.Controls.Add(cmbEditTime, 1, 0);

        var cmbEditStatus = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 5, 0, 5) };
        cmbEditStatus.Items.AddRange(["Scheduled", "Confirmed"]);
        cmbEditStatus.SelectedItem = item.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) ? "Confirmed" : "Scheduled";

        var txtEditSvc = new TextBox { Dock = DockStyle.Fill, Text = item.Service, Margin = new Padding(0, 5, 0, 5) };
        var txtEditNotes = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Text = item.Notes, Margin = new Padding(0, 5, 0, 5) };

        var notesLbl = MakeLbl("Notes");
        notesLbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        notesLbl.Margin = new Padding(0, 8, 0, 0);

        body.Controls.Add(MakeLbl("Date & Time *"), 0, 0); body.Controls.Add(dtRow, 1, 0);
        body.Controls.Add(MakeLbl("Status *"), 0, 1); body.Controls.Add(cmbEditStatus, 1, 1);
        body.Controls.Add(MakeLbl("Service *"), 0, 2); body.Controls.Add(txtEditSvc, 1, 2);
        body.Controls.Add(notesLbl, 0, 3); body.Controls.Add(txtEditNotes, 1, 3);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(18, 9, 18, 9) };
        footer.Paint += (_, pe) => { using var p = new Pen(CardBorder, 1); pe.Graphics.DrawLine(p, 0, 0, footer.Width, 0); };
        var btnSave = new Button { Text = "Save Changes", Dock = DockStyle.Right, Width = 128 };
        RevCareTheme.StylePrimaryButton(btnSave);
        var btnCancel = new Button { Text = "Cancel", Dock = DockStyle.Right, Width = 88, DialogResult = DialogResult.Cancel };
        RevCareTheme.StyleSecondaryButton(btnCancel);
        var sp = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
        footer.Controls.AddRange([btnCancel, sp, btnSave]);

        btnSave.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtEditSvc.Text))
            {
                MessageBox.Show(dlg, "Requested service cannot be empty.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbEditTime.SelectedItem is TimeSlotItem editSlot)
            {
                if (editSlot.IsBooked)
                {
                    MessageBox.Show(dlg, $"That time slot is already booked ({editSlot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DateTime candidate = dtpEdit.Value.Date.Add(editSlot.Time);
                if (editSlot.IsPast && candidate != item.ScheduledLocal)
                {
                    MessageBox.Show(dlg, "Cannot reschedule an appointment into the past.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            btnSave.Enabled = false;
            if (cmbStartTime.SelectedItem is TimeSlotItem slot)
        {
            if (slot.IsBooked)
            {
                MessageBox.Show(FindForm(), $"That time slot is already booked ({slot.ConflictRef}). Please choose an open time slot.", "Slot Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
            if (slot.IsPast)
            {
                MessageBox.Show(FindForm(), "Appointments cannot be scheduled in the past. Please choose a future date or time.", "Invalid Time", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbStartTime.Focus();
                return;
            }
        }

        try
            {
                DateTime editedLocal = CombineDateAndTime(dtpEdit.Value.Date, cmbEditTime);
                await api.Send("PUT", $"crm/appointments/{item.AppointmentId}", new JsonObject
                {
                    ["scheduledStartUtc"] = editedLocal.ToUniversalTime().ToString("O"),
                    ["status"] = cmbEditStatus.SelectedItem?.ToString() ?? item.Status,
                    ["serviceSummary"] = txtEditSvc.Text.Trim(),
                    ["notes"] = txtEditNotes.Text.Trim()
                });
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnSave.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Reschedule Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(hdr);

        if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            await LoadAppointmentsAsync();
    }

    private void RefreshBookingTimeSlots()
    {
        var preferred = cmbStartTime.SelectedItem is TimeSlotItem cur ? cur.Time : new TimeSpan(9, 0, 0);
        PopulateTimeSlots(cmbStartTime, preferred, allItems, excludeAppointmentId: null, selectedDate: dtpStart.Value.Date);
    }

    internal static void PopulateTimeSlots(
        ComboBox cmb,
        TimeSpan selectedTime,
        IEnumerable<AppointmentItem>? existingAppointments = null,
        int? excludeAppointmentId = null,
        DateTime? selectedDate = null)
    {
        cmb.DropDownStyle = ComboBoxStyle.DropDownList;
        cmb.IntegralHeight = false;
        cmb.MaxDropDownItems = 8;
        cmb.DropDownHeight = 196;
        cmb.Items.Clear();

        var dayAppointments = (selectedDate.HasValue && existingAppointments != null)
            ? existingAppointments
                .Where(a => a.AppointmentId != excludeAppointmentId
                    && a.ScheduledLocal.Date == selectedDate.Value.Date
                    && (a.Status.Equals("Scheduled", StringComparison.OrdinalIgnoreCase)
                        || a.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase)))
                .ToList()
            : [];

        int bestOpenIdx = -1;
        double bestOpenDiff = double.MaxValue;
        int bestAnyIdx = 0;
        double bestAnyDiff = double.MaxValue;

        for (int mins = 7 * 60 + 30; mins <= 18 * 60; mins += 30)
        {
            var ts = TimeSpan.FromMinutes(mins);
            var dt = DateTime.Today.Add(ts);
            DateTime? slotStart = selectedDate?.Date.Add(ts);
            DateTime? slotEnd = slotStart?.AddHours(1);

            AppointmentItem? conflict = null;
            if (slotStart.HasValue && slotEnd.HasValue)
            {
                conflict = dayAppointments.FirstOrDefault(a =>
                {
                    DateTime apptStart = a.ScheduledLocal;
                    DateTime apptEnd = apptStart.AddHours(1);
                    return slotStart.Value < apptEnd && slotEnd.Value > apptStart;
                });
            }

            bool isBooked = conflict != null;
            bool isPast = slotStart.HasValue && slotStart.Value < DateTime.Now.AddMinutes(-5);
            string conflictRef = conflict != null ? $"APT-{conflict.AppointmentId:D5}" : "";
            string label = isBooked
                ? $"{dt:hh:mm tt}  — Booked ({conflictRef})"
                : isPast
                    ? $"{dt:hh:mm tt}  — Past"
                    : dt.ToString("hh:mm tt");

            cmb.Items.Add(new TimeSlotItem(ts, label, isBooked, isPast, conflictRef));
            double diff = Math.Abs((ts - selectedTime).TotalMinutes);
            int idx = cmb.Items.Count - 1;
            if (!isBooked && !isPast && diff < bestOpenDiff)
            {
                bestOpenDiff = diff;
                bestOpenIdx = idx;
            }
            if (diff < bestAnyDiff)
            {
                bestAnyDiff = diff;
                bestAnyIdx = idx;
            }
        }
        if (cmb.Items.Count > 0)
            cmb.SelectedIndex = bestOpenIdx >= 0 ? bestOpenIdx : bestAnyIdx;
    }

    internal static DateTime CombineDateAndTime(DateTime date, ComboBox cmb)
    {
        var ts = cmb.SelectedItem is TimeSlotItem slot ? slot.Time : new TimeSpan(9, 0, 0);
        return DateTime.SpecifyKind(date.Date.Add(ts), DateTimeKind.Local);
    }

    private sealed record TimeSlotItem(TimeSpan Time, string Label, bool IsBooked = false, bool IsPast = false, string ConflictRef = "")
    {
        public override string ToString() => Label;
    }
    private sealed record ComboItem(int Id, string Label) { public override string ToString() => Label; }
    internal sealed record AppointmentItem(
        int AppointmentId,
        string Customer,
        string Vehicle,
        string Service,
        DateTime ScheduledLocal,
        string Branch,
        string Status,
        int? JobOrderId,
        string Notes,
        string Advisor);
    private sealed record AppointmentRow(
        int AppointmentId,
        string ApptNo,
        string Customer,
        string Vehicle,
        string Service,
        string Scheduled,
        string Branch,
        string Status,
        string JobOrder);
}
