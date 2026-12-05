#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using crm.domain.entities;

namespace CRM_Revcare_;

internal sealed partial class TenantVehicleManagerDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly int customerId;
    private readonly string customerName;
    private List<JsonObject> vehicles = new();
    private int currentPage = 1;
    private int totalPages = 1;
    private string sortColumn = "";
    private bool sortAscending = true;
    private Button firstBtn = null!, prevBtn = null!, nextBtn = null!, lastBtn = null!;
    private Label pageLabel = null!;

    public TenantVehicleManagerDialogForm() : this(null!, 0, "Customer") { }

    public TenantVehicleManagerDialogForm(TenantApiClient api, int customerId, string customerName)
    {
        InitializeComponent();
        this.api = api;
        this.customerId = customerId;
        this.customerName = customerName;

        RevCareTheme.StyleEnterpriseGrid(vehiclesGrid);
        RevCareTheme.StylePrimaryButton(addVehicleButton);
        RevCareTheme.StyleSecondaryButton(closeButton);
        vehiclesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        plateInput.CharacterCasing = CharacterCasing.Upper;
        yearInput.MaxLength = 4;
        NumericInputValidator.Attach(yearInput, NumericInputKind.IntegerOnly, "Year");

        titleLabel.Text = $"Vehicles — {customerName}";
        subtitleLabel.Text = $"Customer Ref: {RecordReference.Customer(customerId)}";

        var pager = TableViewHelper.CreatePagerBar(
            () => { if (currentPage != 1) { currentPage = 1; RenderPage(); } },
            () => { if (currentPage > 1) { currentPage--; RenderPage(); } },
            () => { if (currentPage < totalPages) { currentPage++; RenderPage(); } },
            () => { if (currentPage != totalPages) { currentPage = totalPages; RenderPage(); } },
            out firstBtn, out prevBtn, out pageLabel, out nextBtn, out lastBtn);
        Controls.Add(pager);
        vehiclesGrid.BringToFront();

        vehiclesGrid.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= vehiclesGrid.Columns.Count) return;
            string col = vehiclesGrid.Columns[e.ColumnIndex].Name;
            if (string.Equals(sortColumn, col, StringComparison.OrdinalIgnoreCase)) sortAscending = !sortAscending;
            else { sortColumn = col; sortAscending = true; }
            currentPage = 1;
            RenderPage();
        };

        addVehicleButton.Click += async (_, _) => await AddVehicleAsync();
        Shown += async (_, _) => await LoadVehiclesAsync();
    }

    private async Task LoadVehiclesAsync()
    {
        if (api == null || customerId <= 0) return;
        try
        {
            var data = (await api.Send("GET", $"crm/vehicles?customerId={customerId}"))?.AsArray();
            vehicles = data?.OfType<JsonObject>().ToList() ?? new List<JsonObject>();
            RenderPage();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load vehicles: " + ex.Message, "Vehicles", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RenderPage()
    {
        var items = new List<JsonObject>(vehicles);
        if (!string.IsNullOrWhiteSpace(sortColumn))
        {
            items.Sort((a, b) =>
            {
                int cmp = TableViewHelper.CompareValues(a[sortColumn]?.ToString(), b[sortColumn]?.ToString());
                return sortAscending ? cmp : -cmp;
            });
        }

        var page = TableViewHelper.SlicePage(items, currentPage, 25, out currentPage, out totalPages);
        var table = new DataTable();
        table.Columns.Add("vehicleId", typeof(string));
        table.Columns.Add("plateNumber", typeof(string));
        table.Columns.Add("make", typeof(string));
        table.Columns.Add("model", typeof(string));
        table.Columns.Add("year", typeof(string));
        table.Columns.Add("color", typeof(string));

        foreach (var v in page)
        {
            int id = v["vehicleId"]?.GetValue<int>() ?? 0;
            table.Rows.Add(RecordReference.Vehicle(id), v["plateNumber"]?.ToString() ?? "Unknown", v["make"]?.ToString() ?? "Unknown",
                v["model"]?.ToString() ?? "Unknown", v["year"]?.ToString() ?? "—", v["color"]?.ToString() ?? "—");
        }

        vehiclesGrid.DataSource = table;
        vehiclesGrid.Columns["vehicleId"]!.HeaderText = "Vehicle Ref";
        vehiclesGrid.Columns["plateNumber"]!.HeaderText = "Plate Number";
        vehiclesGrid.Columns["make"]!.HeaderText = "Make";
        vehiclesGrid.Columns["model"]!.HeaderText = "Model";
        vehiclesGrid.Columns["year"]!.HeaderText = "Year";
        vehiclesGrid.Columns["color"]!.HeaderText = "Color";
        TableViewHelper.ApplySortGlyphs(vehiclesGrid, sortColumn, sortAscending);
        TableViewHelper.UpdatePagerControls(firstBtn, prevBtn, pageLabel, nextBtn, lastBtn, currentPage, totalPages, items.Count, 25);
        vehiclesGrid.ClearSelection();
        vehiclesGrid.CurrentCell = null;
    }

    private async Task AddVehicleAsync()
    {
        if (string.IsNullOrWhiteSpace(plateInput.Text) || string.IsNullOrWhiteSpace(makeInput.Text) || string.IsNullOrWhiteSpace(modelInput.Text))
        {
            MessageBox.Show(this, "Plate number, Make, and Model are required.", "Vehicles", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int? year = null;
        if (!string.IsNullOrWhiteSpace(yearInput.Text))
        {
            if (!int.TryParse(yearInput.Text.Trim(), out int y) || y < 1900 || y > 2100)
            {
                MessageBox.Show(this, "Year must be a 4-digit year between 1900 and 2100 (e.g., 2023).", "Vehicles", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                yearInput.Focus();
                return;
            }
            year = y;
        }
        try
        {
            await api.Send("POST", "crm/vehicles", new JsonObject
            {
                ["customerId"] = customerId,
                ["plateNumber"] = plateInput.Text.Trim().ToUpperInvariant(),
                ["make"] = makeInput.Text.Trim(),
                ["model"] = modelInput.Text.Trim(),
                ["year"] = year,
                ["color"] = colorInput.Text.Trim()
            });
            plateInput.Clear(); makeInput.Clear(); modelInput.Clear(); yearInput.Clear(); colorInput.Clear();
            await LoadVehiclesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Add Vehicle", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
