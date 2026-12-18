#nullable enable
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal static partial class VehicleInputValidator
{
    private static readonly string[] CommonMakes =
    {
        "Toyota", "Honda", "Mitsubishi", "Nissan", "Ford", "Suzuki",
        "Hyundai", "Kia", "Mazda", "Isuzu", "Chevrolet", "Subaru",
        "BMW", "Mercedes-Benz", "Geely", "MG", "Chery", "BYD"
    };

    private static readonly string[] CommonColors =
    {
        "White", "Pearl White", "Black", "Silver", "Gray", "Metallic Gray",
        "Red", "Blue", "Green", "Brown", "Beige", "Orange", "Yellow", "Maroon"
    };

    public static int MaxYear => DateTime.Now.Year + 1;

    [GeneratedRegex(@"^[A-Z]{2,3}-\d{3,4}$", RegexOptions.CultureInvariant)]
    private static partial Regex PlateRegex();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z\s.\-&]{1,39}$", RegexOptions.CultureInvariant)]
    private static partial Regex MakeRegex();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9\s.\-\/]{0,39}$", RegexOptions.CultureInvariant)]
    private static partial Regex ModelRegex();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z\s\-]{1,24}$", RegexOptions.CultureInvariant)]
    private static partial Regex ColorRegex();

    public static void Attach(
        TextBox plateInput,
        TextBox makeInput,
        TextBox modelInput,
        TextBox yearInput,
        TextBox colorInput,
        Action<string?>? onValidationHint = null)
    {
        plateInput.CharacterCasing = CharacterCasing.Upper;
        plateInput.MaxLength = 9;
        plateInput.PlaceholderText = "ABC-1234 (or AB-1234)";

        makeInput.MaxLength = 40;
        makeInput.PlaceholderText = "e.g. Toyota, Honda, Mitsubishi";
        ConfigureAutoComplete(makeInput, CommonMakes);

        modelInput.MaxLength = 40;
        modelInput.PlaceholderText = "e.g. Vios, Civic, Montero Sport";

        yearInput.MaxLength = 4;
        yearInput.PlaceholderText = $"YYYY (1950–{MaxYear})";
        NumericInputValidator.Attach(yearInput, NumericInputKind.IntegerOnly, "Year", msg => onValidationHint?.Invoke(msg));

        colorInput.MaxLength = 25;
        colorInput.PlaceholderText = "e.g. Pearl White, Silver";
        ConfigureAutoComplete(colorInput, CommonColors);

        plateInput.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar)) return;
            char upper = char.ToUpperInvariant(e.KeyChar);
            if (!(char.IsLetterOrDigit(upper) || upper == '-'))
            {
                e.Handled = true;
                onValidationHint?.Invoke("Plate number accepts letters, digits, and '-' only (e.g. ABC-1234).");
                return;
            }
            if (upper == '-' && plateInput.Text.Contains('-'))
                e.Handled = true;
        };

        bool formattingPlate = false;
        plateInput.TextChanged += (_, _) =>
        {
            if (formattingPlate) return;
            string formatted = FormatPlateInput(plateInput.Text);
            if (formatted != plateInput.Text)
            {
                formattingPlate = true;
                int sel = plateInput.SelectionStart;
                int delta = formatted.Length - plateInput.Text.Length;
                plateInput.Text = formatted;
                plateInput.SelectionStart = Math.Clamp(sel + Math.Max(0, delta), 0, formatted.Length);
                formattingPlate = false;
            }
        };

        makeInput.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar)) return;
            if (!(char.IsLetter(e.KeyChar) || e.KeyChar is ' ' or '-' or '.' or '&'))
            {
                e.Handled = true;
                onValidationHint?.Invoke("Make accepts letters, spaces, '-', '.', and '&' only.");
            }
        };

        modelInput.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar)) return;
            if (!(char.IsLetterOrDigit(e.KeyChar) || e.KeyChar is ' ' or '-' or '.' or '/'))
            {
                e.Handled = true;
                onValidationHint?.Invoke("Model accepts letters, digits, spaces, '-', '.', and '/' only.");
            }
        };

        colorInput.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar)) return;
            if (!(char.IsLetter(e.KeyChar) || e.KeyChar is ' ' or '-'))
            {
                e.Handled = true;
                onValidationHint?.Invoke("Color accepts letters, spaces, and '-' only.");
            }
        };
    }

    public static string FormatPlateInput(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        string cleaned = new string(raw.ToUpperInvariant().Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
        if (!cleaned.Contains('-'))
        {
            // Auto-insert hyphen when letters transition into digits (e.g., ABC1234 -> ABC-1234, AB1234 -> AB-1234)
            int firstDigit = -1;
            for (int i = 0; i < cleaned.Length; i++)
            {
                if (char.IsDigit(cleaned[i])) { firstDigit = i; break; }
            }
            if (firstDigit is 2 or 3 && cleaned.Length > firstDigit)
                cleaned = cleaned.Insert(firstDigit, "-");
        }
        return cleaned.Length > 9 ? cleaned[..9] : cleaned;
    }

    public static string? Validate(string? plate, string? make, string? model, string? yearText, string? color)
    {
        string p = FormatPlateInput(plate?.Trim());
        if (string.IsNullOrWhiteSpace(p) || !PlateRegex().IsMatch(p))
            return "Plate number must follow the format ABC-1234 or AB-1234 (2–3 letters, hyphen, 3–4 digits).";

        string mk = (make ?? "").Trim();
        if (string.IsNullOrWhiteSpace(mk) || !MakeRegex().IsMatch(mk))
            return "Make is required and must contain letters only (e.g., Toyota, Honda, Mercedes-Benz).";

        string md = (model ?? "").Trim();
        if (string.IsNullOrWhiteSpace(md) || !ModelRegex().IsMatch(md))
            return "Model is required and must start with a letter or digit (e.g., Vios, CX-5).";

        string yrRaw = (yearText ?? "").Trim();
        if (!string.IsNullOrEmpty(yrRaw))
        {
            if (yrRaw.Length != 4 || !int.TryParse(yrRaw, out int yr) || yr < 1950 || yr > MaxYear)
                return $"Vehicle year must be a 4-digit year between 1950 and {MaxYear} (e.g., 2023).";
        }

        string clr = (color ?? "").Trim();
        if (!string.IsNullOrEmpty(clr) && !ColorRegex().IsMatch(clr))
            return "Color must contain letters, spaces, or '-' only (e.g., Pearl White).";

        return null;
    }

    private static void ConfigureAutoComplete(TextBox box, string[] items)
    {
        var src = new AutoCompleteStringCollection();
        src.AddRange(items);
        box.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        box.AutoCompleteSource = AutoCompleteSource.CustomSource;
        box.AutoCompleteCustomSource = src;
    }
}
