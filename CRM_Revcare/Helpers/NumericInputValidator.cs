#nullable enable
using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal enum NumericInputKind
{
    DigitsOnly,
    DecimalCurrency,
    IntegerOnly
}

/// <summary>
/// Reusable numeric input validator and TextBox guard supporting typing, keyboard paste, right-click paste,
/// selection replacement, leading-zero preservation, and inline validation feedback.
/// </summary>
internal static class NumericInputValidator
{
    public static string ComputeNextText(string currentText, int selectionStart, int selectionLength, string insertedText)
    {
        currentText ??= string.Empty;
        insertedText ??= string.Empty;
        int start = Math.Clamp(selectionStart, 0, currentText.Length);
        int len = Math.Clamp(selectionLength, 0, currentText.Length - start);
        return currentText[..start] + insertedText + currentText[(start + len)..];
    }

    public static bool IsValidCandidate(string text, NumericInputKind kind, CultureInfo? culture = null)
    {
        if (string.IsNullOrEmpty(text)) return true;

        return kind switch
        {
            NumericInputKind.DigitsOnly or NumericInputKind.IntegerOnly =>
                text.All(c => c is >= '0' and <= '9'),

            NumericInputKind.DecimalCurrency =>
                IsValidDecimalCurrency(text, culture ?? CultureInfo.CurrentCulture),

            _ => false
        };
    }

    private static bool IsValidDecimalCurrency(string text, CultureInfo culture)
    {
        string sep = culture.NumberFormat.NumberDecimalSeparator;
        if (string.IsNullOrEmpty(sep)) sep = ".";

        int sepIndex = text.IndexOf(sep, StringComparison.Ordinal);
        if (sepIndex < 0)
            return text.All(c => c is >= '0' and <= '9');

        if (text.IndexOf(sep, sepIndex + sep.Length, StringComparison.Ordinal) >= 0)
            return false;

        string integerPart = text[..sepIndex];
        string fractionalPart = text[(sepIndex + sep.Length)..];

        if (!integerPart.All(c => c is >= '0' and <= '9')) return false;
        if (!fractionalPart.All(c => c is >= '0' and <= '9')) return false;
        if (fractionalPart.Length > 2) return false;

        return integerPart.Length > 0 || fractionalPart.Length > 0;
    }

    public static string? GetValidationError(
        string? text,
        string fieldLabel,
        NumericInputKind kind,
        bool required = false,
        CultureInfo? culture = null)
    {
        string value = text?.Trim() ?? string.Empty;
        if (value.Length == 0)
            return required ? $"{fieldLabel} is required." : null;

        culture ??= CultureInfo.CurrentCulture;
        switch (kind)
        {
            case NumericInputKind.DigitsOnly:
                if (!value.All(c => c is >= '0' and <= '9'))
                    return $"{fieldLabel} must contain digits 0-9 only.";
                return null;

            case NumericInputKind.IntegerOnly:
                if (!value.All(c => c is >= '0' and <= '9'))
                    return $"{fieldLabel} must be a whole number (digits 0-9 only).";
                return null;

            case NumericInputKind.DecimalCurrency:
                if (!IsValidDecimalCurrency(value, culture) ||
                    !decimal.TryParse(value, NumberStyles.AllowDecimalPoint, culture, out _))
                {
                    string sep = culture.NumberFormat.NumberDecimalSeparator;
                    return $"{fieldLabel} must be a valid amount (digits and at most 2 decimal places using '{sep}').";
                }
                return null;

            default:
                return null;
        }
    }

    public static void Attach(
        TextBox textBox,
        NumericInputKind kind,
        string fieldLabel,
        Action<string?>? onInlineValidation = null,
        CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentCulture;
        textBox.ShortcutsEnabled = true;

        void Notify(string? msg) => onInlineValidation?.Invoke(msg);

        textBox.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar)) return;

            string next = ComputeNextText(textBox.Text, textBox.SelectionStart, textBox.SelectionLength, e.KeyChar.ToString());
            if (!IsValidCandidate(next, kind, culture))
            {
                e.Handled = true;
                Notify(GetRejectionMessage(kind, fieldLabel, culture));
            }
            else
            {
                Notify(null);
            }
        };

        var pasteGuard = new PasteInterceptWindow(textBox, pasted =>
        {
            string next = ComputeNextText(textBox.Text, textBox.SelectionStart, textBox.SelectionLength, pasted);
            if (!IsValidCandidate(next, kind, culture))
            {
                Notify(GetRejectionMessage(kind, fieldLabel, culture));
                return false;
            }
            Notify(null);
            return true;
        });

        textBox.HandleCreated += (_, _) => pasteGuard.EnsureAttached();
        textBox.HandleDestroyed += (_, _) => pasteGuard.ReleaseHandle();
        if (textBox.IsHandleCreated)
            pasteGuard.EnsureAttached();
    }

    private static string GetRejectionMessage(NumericInputKind kind, string fieldLabel, CultureInfo culture) => kind switch
    {
        NumericInputKind.DigitsOnly => $"{fieldLabel} accepts digits 0-9 only.",
        NumericInputKind.IntegerOnly => $"{fieldLabel} accepts whole numbers (0-9) only.",
        NumericInputKind.DecimalCurrency => $"{fieldLabel} accepts digits and '{culture.NumberFormat.NumberDecimalSeparator}' with at most 2 decimal places.",
        _ => $"Invalid input for {fieldLabel}."
    };

    private sealed class PasteInterceptWindow : NativeWindow
    {
        private const int WM_PASTE = 0x0302;
        private readonly TextBox _box;
        private readonly Func<string, bool> _allowPaste;

        public PasteInterceptWindow(TextBox box, Func<string, bool> allowPaste)
        {
            _box = box;
            _allowPaste = allowPaste;
        }

        public void EnsureAttached()
        {
            if (Handle == IntPtr.Zero && _box.IsHandleCreated)
                AssignHandle(_box.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_PASTE)
            {
                string clip = Clipboard.ContainsText() ? Clipboard.GetText() : string.Empty;
                if (!_allowPaste(clip))
                    return;
            }
            base.WndProc(ref m);
        }
    }
}
