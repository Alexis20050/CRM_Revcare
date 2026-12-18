using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;
public partial class TenantJobOrderForm : TenantEntryForm
{
    private IReadOnlyDictionary<string, decimal> servicePrices = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> allServiceNames = new();
    private readonly HashSet<string> checkedServiceNames = new(StringComparer.OrdinalIgnoreCase);
    private TenantApiClient api;
    private int? pendingInitialVehicleId;

    public TenantJobOrderForm()
    {
        InitializeComponent();
        Width = Math.Max(Width, 1020);
        MinimumSize = new System.Drawing.Size(880, 560);
        clearServicesButton.Click += OnClearServicesClicked;
        serviceSearchInput.TextChanged += (_, _) => ApplyServiceFilter();
    }

    protected override void OnBeforeSave()
    {
        if (!string.IsNullOrEmpty(serviceSearchInput.Text))
            serviceSearchInput.Clear();
    }

    internal void ConfigureCustomerVehicles(TenantApiClient client, int? initialVehicleId)
    {
        api = client;
        pendingInitialVehicleId = initialVehicleId;

        vehicleIdInput.DisplayMember = "Label";
        vehicleIdInput.SelectedIndexChanged -= OnVehicleSelected;
        vehicleIdInput.SelectedIndexChanged += OnVehicleSelected;

        customerIdInput.SelectedIndexChanged -= OnCustomerChanged;
        customerIdInput.SelectedIndexChanged += OnCustomerChanged;

        _ = LoadVehiclesForCurrentCustomerAsync();
    }

    private async void OnCustomerChanged(object sender, EventArgs e)
    {
        pendingInitialVehicleId = null;
        vehicleDetailsInput.Clear();
        await LoadVehiclesForCurrentCustomerAsync();
    }

    private void OnVehicleSelected(object sender, EventArgs e)
    {
        if (vehicleIdInput.SelectedItem is TenantChoice choice && choice.Value != null)
        {
            string label = choice.Label;
            int idx = label.IndexOf(" [", StringComparison.Ordinal);
            string display = idx > 0 && label.EndsWith("]", StringComparison.Ordinal)
                ? $"{label[..idx]} ({label[(idx + 2)..^1]})"
                : label;
            if (!string.IsNullOrWhiteSpace(display))
                vehicleDetailsInput.Text = display;
        }
    }

    private async Task LoadVehiclesForCurrentCustomerAsync()
    {
        if (api == null) return;
        var custChoice = customerIdInput.SelectedItem as TenantChoice;
        int? custId = custChoice?.Value != null && int.TryParse(custChoice.Value.ToString(), out int parsed) ? parsed : null;

        var items = new List<TenantChoice> { new("-- Enter vehicle details manually --", null) };
        if (custId.HasValue)
        {
            try
            {
                var arr = (await api.Send("GET", $"crm/vehicles?customerId={custId.Value}"))?.AsArray();
                if (arr != null)
                {
                    foreach (var node in arr.OfType<JsonObject>())
                    {
                        if (node["vehicleId"] == null) continue;
                        string plate = node["plateNumber"]?.ToString() ?? "";
                        string makeModel = $"{node["year"]?.ToString() ?? ""} {node["make"]?.ToString() ?? ""} {node["model"]?.ToString() ?? ""}".Trim();
                        string disp = node["displayName"]?.ToString();
                        if (string.IsNullOrWhiteSpace(disp)) disp = string.IsNullOrWhiteSpace(makeModel) ? plate : makeModel;
                        bool hasPlate = !string.IsNullOrWhiteSpace(plate) && disp.Contains(plate, StringComparison.OrdinalIgnoreCase);
                        string label = string.IsNullOrWhiteSpace(plate) || hasPlate ? disp : $"{disp} [{plate}]";
                        items.Add(new TenantChoice(label, node["vehicleId"]!.DeepClone()));
                    }
                }
            }
            catch
            {
            }
        }

        vehicleIdInput.DataSource = items;
        if (pendingInitialVehicleId.HasValue)
        {
            var match = items.FirstOrDefault(c => c.Value?.ToString() == pendingInitialVehicleId.Value.ToString());
            if (match != null) vehicleIdInput.SelectedItem = match;
            else vehicleIdInput.SelectedIndex = 0;
        }
        else if (items.Count > 1)
        {
            vehicleIdInput.SelectedIndex = 1;
        }
        else
        {
            vehicleIdInput.SelectedIndex = 0;
        }
    }

    internal int? SelectedVehicleId =>
        vehicleIdInput.SelectedItem is TenantChoice c && c.Value != null && int.TryParse(c.Value.ToString(), out int vid)
            ? vid
            : null;

    internal void ConfigureServicePricing(IReadOnlyDictionary<string, decimal> prices, bool autoPopulateInitialTotal)
    {
        servicePrices = prices ?? new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        allServiceNames.Clear();
        checkedServiceNames.Clear();
        for (int i = 0; i < requestedServicesInput.Items.Count; i++)
        {
            if (requestedServicesInput.Items[i] is string s)
            {
                allServiceNames.Add(s);
                if (requestedServicesInput.GetItemChecked(i))
                    checkedServiceNames.Add(s);
            }
        }
        requestedServicesInput.FormattingEnabled = true;
        requestedServicesInput.Format -= FormatServiceWithPrice;
        requestedServicesInput.Format += FormatServiceWithPrice;
        requestedServicesInput.ItemCheck -= OnServiceItemCheck;
        requestedServicesInput.ItemCheck += OnServiceItemCheck;
        requestedServicesInput.Refresh();

        ConfigureServicePlans();

        if (autoPopulateInitialTotal && string.IsNullOrWhiteSpace(totalEstimatedCostInput.Text))
        {
            UpdateEstimatedTotal();
        }
    }

    private void ConfigureServicePlans()
    {
        var plans = new List<TenantChoice> { new("-- Custom / Select individual services --", null) };
        foreach (var plan in CRM.infrastructure.services.JobServices.ServicePlans)
        {
            plans.Add(new TenantChoice($"[{plan.DepartmentScope}] {plan.Name} — ₱{plan.PackagePrice:N2}", JsonValue.Create(plan.PlanCode)));
        }
        servicePlanInput.DisplayMember = "Label";
        servicePlanInput.SelectedIndexChanged -= OnServicePlanSelected;
        servicePlanInput.DataSource = plans;
        servicePlanInput.SelectedIndex = 0;
        servicePlanInput.SelectedIndexChanged += OnServicePlanSelected;
    }

    private void OnServicePlanSelected(object sender, EventArgs e)
    {
        if (servicePlanInput.SelectedItem is not TenantChoice choice || choice.Value == null)
            return;

        string planCode = choice.Value.ToString();
        var plan = CRM.infrastructure.services.JobServices.ServicePlans
            .FirstOrDefault(p => string.Equals(p.PlanCode, planCode, StringComparison.OrdinalIgnoreCase));
        if (plan == null) return;

        requestedServicesInput.ItemCheck -= OnServiceItemCheck;
        try
        {
            var included = new HashSet<string>(plan.Services, StringComparer.OrdinalIgnoreCase);
            foreach (var svc in included) checkedServiceNames.Add(svc);
            for (int i = 0; i < requestedServicesInput.Items.Count; i++)
            {
                if (requestedServicesInput.Items[i] is string svcName && included.Contains(svcName))
                    requestedServicesInput.SetItemChecked(i, true);
            }
        }
        finally
        {
            requestedServicesInput.ItemCheck += OnServiceItemCheck;
        }
        totalEstimatedCostInput.Text = plan.PackagePrice.ToString("0.00", CultureInfo.CurrentCulture);
        int selectedCount = requestedServicesInput.CheckedItems.Count;
        servicesSummaryLabel.Text = $"{selectedCount} service{(selectedCount == 1 ? "" : "s")} selected  •  Package ₱{plan.PackagePrice:N2}";
    }

    private void OnClearServicesClicked(object sender, EventArgs e)
    {
        checkedServiceNames.Clear();
        requestedServicesInput.ItemCheck -= OnServiceItemCheck;
        try
        {
            for (int i = 0; i < requestedServicesInput.Items.Count; i++)
                requestedServicesInput.SetItemChecked(i, false);
        }
        finally
        {
            requestedServicesInput.ItemCheck += OnServiceItemCheck;
        }
        if (servicePlanInput.Items.Count > 0) servicePlanInput.SelectedIndex = 0;
        UpdateEstimatedTotal();
    }

    private void ApplyServiceFilter()
    {
        if (allServiceNames.Count == 0) return;
        string q = serviceSearchInput.Text.Trim();
        var filtered = string.IsNullOrEmpty(q)
            ? allServiceNames
            : allServiceNames.Where(s => s.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        requestedServicesInput.ItemCheck -= OnServiceItemCheck;
        requestedServicesInput.BeginUpdate();
        try
        {
            requestedServicesInput.Items.Clear();
            foreach (var name in filtered)
            {
                int idx = requestedServicesInput.Items.Add(name);
                if (checkedServiceNames.Contains(name))
                    requestedServicesInput.SetItemChecked(idx, true);
            }
        }
        finally
        {
            requestedServicesInput.EndUpdate();
            requestedServicesInput.ItemCheck += OnServiceItemCheck;
        }
    }

    private void FormatServiceWithPrice(object sender, ListControlConvertEventArgs e)
    {
        if (e.ListItem is string name && servicePrices.TryGetValue(name, out decimal price))
        {
            e.Value = $"{name}  —  ₱{price:N2}";
        }
    }

    private void OnServiceItemCheck(object sender, ItemCheckEventArgs e)
    {
        if (e.Index >= 0 && e.Index < requestedServicesInput.Items.Count && requestedServicesInput.Items[e.Index] is string name)
        {
            if (e.NewValue == CheckState.Checked) checkedServiceNames.Add(name);
            else checkedServiceNames.Remove(name);
        }
        UpdateEstimatedTotal(e.Index, e.NewValue);
    }

    private void UpdateEstimatedTotal(int? togglingIndex = null, CheckState? newState = null)
    {
        decimal total = 0m;
        int count = 0;
        if (allServiceNames.Count > 0)
        {
            foreach (var name in checkedServiceNames)
            {
                count++;
                if (servicePrices.TryGetValue(name, out decimal price))
                    total += price;
            }
        }
        else
        {
            for (int i = 0; i < requestedServicesInput.Items.Count; i++)
            {
                bool isChecked = togglingIndex == i && newState.HasValue
                    ? newState.Value == CheckState.Checked
                    : requestedServicesInput.GetItemChecked(i);
                if (isChecked)
                {
                    count++;
                    if (requestedServicesInput.Items[i] is string name && servicePrices.TryGetValue(name, out decimal price))
                        total += price;
                }
            }
        }
        totalEstimatedCostInput.Text = total.ToString("0.00", CultureInfo.CurrentCulture);
        servicesSummaryLabel.Text = $"{count} service{(count == 1 ? "" : "s")} selected  •  Est. ₱{total:N2}";
    }
}

