#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using crm.domain.entities;

namespace CRM_Revcare_
{
    public sealed class BusinessDetails
    {
        public string Name { get; set; } = "RevCare Auto Hub";
        public string? Tagline { get; set; } = "Automotive Care, Repair & Maintenance Specialists";
        public string? Address { get; set; }
        public string? Contact { get; set; }
    }

    public sealed class MechanicWorkOrderData
    {
        public int JobOrderId { get; set; }
        public string EstimateReference { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string VehicleDetails { get; set; } = string.Empty;
        public string IntakeNotes { get; set; } = string.Empty;
        public string JobStatus { get; set; } = "In Progress";
        public string AssignedMechanic { get; set; } = "Unassigned";
        public DateTime PrintDate { get; set; } = DateTime.UtcNow;
        public List<MechanicTaskItem> Tasks { get; set; } = new();
    }

    public sealed class MechanicTaskItem
    {
        public int TaskId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string AssignedTechnician { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public string ReviewStatus { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
    }

    public sealed class PaymentReceiptData
    {
        public string HistoricalQualification { get; set; } = string.Empty;
        public int PaymentId { get; set; }
        public string ReceiptReference => ReportTemplateBuilder.FormatReceiptReference(PaymentId);
        public DateTime PaymentDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int JobOrderId { get; set; }
        public string VehicleDetails { get; set; } = string.Empty;
        public string PaymentType { get; set; } = "Downpayment";
        public string PaymentMethod { get; set; } = "Cash";
        public decimal AmountReceived { get; set; }
        public decimal AmountPaid { get => AmountReceived; set => AmountReceived = value; }
        public decimal? TotalEstimatedCost { get; set; }
        public decimal PromoDiscount { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalPaidValid { get => TotalPaid; set => TotalPaid = value; }
        public decimal? OutstandingBalance { get; set; }
        public decimal? CustomerCredit { get; set; }
        public string RecordedBy { get; set; } = string.Empty;
        public string PrintedBy { get; set; } = string.Empty;
        public bool IsVoided { get; set; }
        public string VoidReason { get; set; } = string.Empty;
        public DateTime? VoidedAtUtc { get; set; }
        public DateTime CalculatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public static class ReportTemplateBuilder
    {
        [Obsolete("Pass BusinessDetails explicitly when generating documents to prevent shared mutable state across tenants.")]
        public static BusinessDetails CurrentBusiness { get; set; } = new();

        public static string FormatReceiptReference(int paymentId) => Payment.FormatReceiptReference(paymentId);
        public static string FormatUnpaddedReceiptReference(int paymentId) => Payment.FormatUnpaddedReceiptReference(paymentId);
        public static bool MatchesReceiptReference(int paymentId, string query) => Payment.MatchesReference(paymentId, query);

        public static string FormatUtcTimestamp(DateTime dt)
        {
            var utc = dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
            return $"{utc:yyyy-MM-dd HH:mm} UTC";
        }

        private static string RenderBrandSub(BusinessDetails business)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(business.Tagline))
            {
                sb.Append(WebUtility.HtmlEncode(business.Tagline.Trim()));
            }

            var contactParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(business.Address))
            {
                contactParts.Add(WebUtility.HtmlEncode(business.Address.Trim()));
            }
            if (!string.IsNullOrWhiteSpace(business.Contact))
            {
                contactParts.Add(WebUtility.HtmlEncode(business.Contact.Trim()));
            }

            if (contactParts.Count > 0)
            {
                if (sb.Length > 0) sb.Append("<br/>");
                sb.Append(string.Join(" &bull; ", contactParts));
            }
            return sb.ToString();
        }

        public static string BuildMechanicCopyHtml(MechanicWorkOrderData data, BusinessDetails? business = null)
        {
            business ??= new BusinessDetails();
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang='en'>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'/>");
            sb.AppendLine("<title>Mechanic's Job Order Copy - " + crm.domain.entities.RecordReference.JobOrder(data.JobOrderId) + "</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("  * { box-sizing: border-box; }");
            sb.AppendLine("  body { font-family: 'Segoe UI', Arial, sans-serif; margin: 0; padding: 24px; color: #1c2638; background-color: #fff; font-size: 13px; line-height: 1.4; }");
            sb.AppendLine("  .header { border-bottom: 2px solid #0078d7; padding-bottom: 12px; margin-bottom: 18px; display: table; width: 100%; }");
            sb.AppendLine("  .header-left { display: table-cell; vertical-align: top; width: 60%; }");
            sb.AppendLine("  .header-right { display: table-cell; vertical-align: top; text-align: right; width: 40%; }");
            sb.AppendLine("  .brand-title { font-size: 22px; font-weight: bold; color: #0078d7; margin: 0; }");
            sb.AppendLine("  .brand-sub { font-size: 11px; color: #555; margin-top: 2px; }");
            sb.AppendLine("  .doc-title { font-size: 16px; font-weight: bold; color: #222; margin: 0; text-transform: uppercase; letter-spacing: 0.5px; }");
            sb.AppendLine("  .doc-meta { font-size: 12px; color: #444; margin-top: 4px; }");
            sb.AppendLine("  .info-table { width: 100%; border-collapse: collapse; margin-bottom: 18px; page-break-inside: avoid; }");
            sb.AppendLine("  .info-table td { padding: 6px 10px; vertical-align: top; border: 1px solid #e1e4e8; }");
            sb.AppendLine("  .info-label { font-weight: bold; background-color: #f6f8fa; width: 18%; color: #333; }");
            sb.AppendLine("  .info-val { width: 32%; }");
            sb.AppendLine("  .section-title { font-size: 14px; font-weight: bold; background-color: #0078d7; color: white; padding: 6px 10px; margin-top: 14px; margin-bottom: 0; border-radius: 2px 2px 0 0; }");
            sb.AppendLine("  .task-table { width: 100%; border-collapse: collapse; margin-bottom: 18px; }");
            sb.AppendLine("  .task-table th { background-color: #f1f4f8; color: #24292e; font-weight: 600; text-align: left; padding: 8px 10px; border: 1px solid #d1d5da; font-size: 12px; }");
            sb.AppendLine("  .task-table td { padding: 8px 10px; border: 1px solid #e1e4e8; vertical-align: top; word-break: break-word; }");
            sb.AppendLine("  .task-table tr { page-break-inside: avoid; }");
            sb.AppendLine("  .task-table tr:nth-child(even) { background-color: #fbfcfd; }");
            sb.AppendLine("  .checkbox-box { display: inline-block; width: 14px; height: 14px; border: 1.5px solid #333; vertical-align: middle; margin-right: 4px; }");
            sb.AppendLine("  .notes-box { border: 1px dashed #abb2bf; padding: 10px; background-color: #fdfefe; margin-bottom: 18px; min-height: 40px; page-break-inside: avoid; word-break: break-word; }");
            sb.AppendLine("  .signatures-table { width: 100%; border-collapse: collapse; margin-top: 28px; page-break-inside: avoid; }");
            sb.AppendLine("  .signatures-table td { width: 50%; vertical-align: top; padding: 0 15px; }");
            sb.AppendLine("  .sig-line { border-top: 1px solid #333; margin-top: 45px; text-align: center; padding-top: 6px; font-size: 11px; }");
            sb.AppendLine("  .footer { border-top: 1px solid #e1e4e8; padding-top: 10px; margin-top: 24px; font-size: 11px; color: #777; text-align: center; page-break-inside: avoid; }");
            sb.AppendLine("  @media print {");
            sb.AppendLine("    @page { margin: 12mm; }");
            sb.AppendLine("    body { padding: 0; font-size: 12px; }");
            sb.AppendLine("    .section-title { -webkit-print-color-adjust: exact; print-color-adjust: exact; }");
            sb.AppendLine("    .signatures-table { page-break-inside: avoid; }");
            sb.AppendLine("    .task-table tr { page-break-inside: avoid; }");
            sb.AppendLine("  }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");

            // Header
            sb.AppendLine("<div class='header'>");
            sb.AppendLine("  <div class='header-left'>");
            sb.AppendLine($"    <div class='brand-title'>{WebUtility.HtmlEncode(business.Name)}</div>");
            string subHtml = RenderBrandSub(business);
            if (!string.IsNullOrWhiteSpace(subHtml))
            {
                sb.AppendLine($"    <div class='brand-sub'>{subHtml}</div>");
            }
            sb.AppendLine("  </div>");
            sb.AppendLine("  <div class='header-right'>");
            sb.AppendLine("    <div class='doc-title'>Mechanic's Job Order Copy</div>");
            sb.AppendLine($"    <div class='doc-meta'><strong>Job Order:</strong> {crm.domain.entities.RecordReference.JobOrder(data.JobOrderId)} (JOB-{data.JobOrderId:D4})</div>");
            sb.AppendLine($"    <div class='doc-meta'><strong>Recorded Reference:</strong> {WebUtility.HtmlEncode(data.EstimateReference)}</div>");
            sb.AppendLine($"    <div class='doc-meta'><strong>Print Date:</strong> {FormatUtcTimestamp(data.PrintDate)}</div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("</div>");

            // Vehicle and Customer Info (Contacts and financial details strictly excluded)
            sb.AppendLine("<table class='info-table'>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='info-label'>Customer:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.CustomerName)}</strong></td>");
            sb.AppendLine("    <td class='info-label'>Job Status:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.JobStatus)}</strong></td>");
            sb.AppendLine("  </tr>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='info-label'>Vehicle:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.VehicleDetails)}</strong></td>");
            sb.AppendLine("    <td class='info-label'>Assigned Mechanic:</td>");
            sb.AppendLine($"    <td class='info-val'><strong style='color:#0078d7;'>{WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(data.AssignedMechanic) ? "Unassigned" : data.AssignedMechanic)}</strong></td>");
            sb.AppendLine("  </tr>");
            sb.AppendLine("</table>");

            // Intake / Mechanic Instructions
            if (!string.IsNullOrWhiteSpace(data.IntakeNotes))
            {
                sb.AppendLine("<div class='section-title'>Intake &amp; Service Instructions</div>");
                sb.AppendLine($"<div class='notes-box'>{WebUtility.HtmlEncode(data.IntakeNotes).Replace("\n", "<br/>")}</div>");
            }

            // Tasks Table
            sb.AppendLine("<div class='section-title'>Requested Services &amp; Work Tasks</div>");
            sb.AppendLine("<table class='task-table'>");
            sb.AppendLine("  <thead>");
            sb.AppendLine("    <tr>");
            sb.AppendLine("      <th style='width: 34px; text-align: center;'>Done</th>");
            sb.AppendLine("      <th style='width: 65px;'>Task #</th>");
            sb.AppendLine("      <th style='width: 30%;'>Service / Task</th>");
            sb.AppendLine("      <th style='width: 20%;'>Assigned Tech</th>");
            sb.AppendLine("      <th style='width: 15%;'>Status</th>");
            sb.AppendLine("      <th>Mechanic Notes / Inspection Findings</th>");
            sb.AppendLine("    </tr>");
            sb.AppendLine("  </thead>");
            sb.AppendLine("  <tbody>");

            if (data.Tasks.Count == 0)
            {
                sb.AppendLine("    <tr><td colspan='6' style='text-align: center; color: #777; padding: 16px;'>No tasks requested for this job yet. Services must be assigned through Job Orders.</td></tr>");
            }
            else
            {
                foreach (var t in data.Tasks)
                {
                    bool isDone = string.Equals(t.Status, "Done", StringComparison.OrdinalIgnoreCase);
                    string checkHtml = isDone ? "<span style='font-weight:bold; color:#0078d7;'>&#10003;</span>" : "<span class='checkbox-box'></span>";
                    string statusDisp = WebUtility.HtmlEncode(t.Status);

                    sb.AppendLine("    <tr>");
                    sb.AppendLine($"      <td style='text-align: center; vertical-align: middle;'>{checkHtml}</td>");
                    sb.AppendLine($"      <td>#{t.TaskId}</td>");
                    sb.AppendLine($"      <td><strong>{WebUtility.HtmlEncode(t.ServiceName)}</strong></td>");
                    sb.AppendLine($"      <td>{WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(t.AssignedTechnician) ? "Unassigned" : t.AssignedTechnician)}</td>");
                    sb.AppendLine($"      <td>{statusDisp}</td>");
                    sb.AppendLine($"      <td>{WebUtility.HtmlEncode(t.Notes)}</td>");
                    sb.AppendLine("    </tr>");
                }
            }

            sb.AppendLine("  </tbody>");
            sb.AppendLine("</table>");

            // Signatures
            sb.AppendLine("<table class='signatures-table'>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td>");
            sb.AppendLine("      <div class='sig-line'><strong>Assigned Mechanic / Technician</strong><br/>Signature over Printed Name &amp; Date</div>");
            sb.AppendLine("    </td>");
            sb.AppendLine("    <td>");
            sb.AppendLine("      <div class='sig-line'><strong>Lead Mechanic / QA Inspector</strong><br/>Approval Signature &amp; Date</div>");
            sb.AppendLine("    </td>");
            sb.AppendLine("  </tr>");
            sb.AppendLine("</table>");

            // Footer
            sb.AppendLine("<div class='footer'>");
            sb.AppendLine($"  {WebUtility.HtmlEncode(business.Name)} Workshop Management &bull; Work Order Copy &bull; Confirmed mechanical repair documentation.");
            sb.AppendLine("</div>");

            sb.AppendLine("</body>");
            sb.AppendLine("</html>");
            return sb.ToString();
        }

        public static string BuildReceiptHtml(PaymentReceiptData data, BusinessDetails? business = null) => BuildPaymentReceiptHtml(data, business);

        public static string BuildPaymentReceiptHtml(PaymentReceiptData data, BusinessDetails? business = null)
        {
            business ??= new BusinessDetails();
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang='en'>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'/>");
            sb.AppendLine("<title>Payment Receipt - " + WebUtility.HtmlEncode(data.ReceiptReference) + "</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("  * { box-sizing: border-box; }");
            sb.AppendLine("  body { font-family: 'Segoe UI', Arial, sans-serif; margin: 0; padding: 24px; color: #1c2638; background-color: #fff; font-size: 13px; line-height: 1.4; }");
            sb.AppendLine("  .header { border-bottom: 2px solid #28a745; padding-bottom: 12px; margin-bottom: 18px; display: table; width: 100%; }");
            sb.AppendLine("  .header.voided { border-bottom-color: #dc3545; }");
            sb.AppendLine("  .header-left { display: table-cell; vertical-align: top; width: 60%; }");
            sb.AppendLine("  .header-right { display: table-cell; vertical-align: top; text-align: right; width: 40%; }");
            sb.AppendLine("  .brand-title { font-size: 22px; font-weight: bold; color: #28a745; margin: 0; }");
            sb.AppendLine("  .brand-title.voided { color: #dc3545; }");
            sb.AppendLine("  .brand-sub { font-size: 11px; color: #555; margin-top: 2px; }");
            sb.AppendLine("  .doc-title { font-size: 16px; font-weight: bold; color: #222; margin: 0; text-transform: uppercase; letter-spacing: 0.5px; }");
            sb.AppendLine("  .doc-meta { font-size: 12px; color: #444; margin-top: 4px; }");
            sb.AppendLine("  .void-banner { background-color: #f8d7da; border: 2px solid #f5c6cb; color: #721c24; padding: 12px 16px; margin-bottom: 18px; text-align: center; font-weight: bold; font-size: 14px; border-radius: 4px; page-break-inside: avoid; }");
            sb.AppendLine("  .info-table { width: 100%; border-collapse: collapse; margin-bottom: 18px; page-break-inside: avoid; }");
            sb.AppendLine("  .info-table td { padding: 6px 10px; vertical-align: top; border: 1px solid #e1e4e8; }");
            sb.AppendLine("  .info-label { font-weight: bold; background-color: #f6f8fa; width: 22%; color: #333; }");
            sb.AppendLine("  .info-val { width: 28%; }");
            sb.AppendLine("  .section-title { font-size: 14px; font-weight: bold; background-color: #28a745; color: white; padding: 6px 10px; margin-top: 14px; margin-bottom: 0; border-radius: 2px 2px 0 0; }");
            sb.AppendLine("  .section-title.voided { background-color: #dc3545; }");
            sb.AppendLine("  .payment-highlight { background-color: #eaf7ed; border: 2px solid #28a745; padding: 14px 18px; margin-bottom: 18px; border-radius: 4px; display: table; width: 100%; page-break-inside: avoid; }");
            sb.AppendLine("  .payment-highlight.voided { background-color: #fdf2f2; border-color: #dc3545; }");
            sb.AppendLine("  .hl-cell { display: table-cell; vertical-align: middle; }");
            sb.AppendLine("  .hl-label { font-size: 12px; font-weight: 600; color: #555; text-transform: uppercase; }");
            sb.AppendLine("  .hl-amount { font-size: 24px; font-weight: bold; color: #28a745; }");
            sb.AppendLine("  .hl-amount.voided { color: #dc3545; text-decoration: line-through; }");
            sb.AppendLine("  .summary-table { width: 100%; border-collapse: collapse; margin-bottom: 18px; page-break-inside: avoid; }");
            sb.AppendLine("  .summary-table td { padding: 8px 12px; border: 1px solid #e1e4e8; }");
            sb.AppendLine("  .summary-label { font-weight: 600; width: 60%; }");
            sb.AppendLine("  .summary-val { text-align: right; width: 40%; font-family: 'Consolas', monospace; font-size: 13px; }");
            sb.AppendLine("  .disclaimer { font-size: 11px; color: #666; font-style: italic; border-top: 1px solid #e1e4e8; padding-top: 10px; margin-top: 20px; text-align: center; page-break-inside: avoid; }");
            sb.AppendLine("  .footer { border-top: 1px solid #e1e4e8; padding-top: 10px; margin-top: 16px; font-size: 11px; color: #777; text-align: center; page-break-inside: avoid; }");
            sb.AppendLine("  @media print {");
            sb.AppendLine("    @page { margin: 12mm; }");
            sb.AppendLine("    body { padding: 0; font-size: 12px; }");
            sb.AppendLine("    .section-title, .payment-highlight { -webkit-print-color-adjust: exact; print-color-adjust: exact; }");
            sb.AppendLine("    tr { page-break-inside: avoid; }");
            sb.AppendLine("  }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");

            // Void Banner if Voided
            if (data.IsVoided)
            {
                bool isCounterfeit = !string.IsNullOrWhiteSpace(data.VoidReason) &&
                    data.VoidReason.Contains("Counterfeit", StringComparison.OrdinalIgnoreCase);
                string bannerTitle = isCounterfeit
                    ? "&#9888; VOIDED — COUNTERFEIT CASH &#9888;"
                    : "&#9888; VOIDED PAYMENT RECORD &#9888;";
                sb.AppendLine("<div class='void-banner'>");
                sb.AppendLine($"  {bannerTitle}<br/>");
                sb.AppendLine("  <span style='font-size: 12px; font-weight: normal;'>This payment has been voided and is excluded from current billing totals. Retained strictly for audit history.</span>");
                if (!string.IsNullOrWhiteSpace(data.VoidReason))
                {
                    sb.AppendLine($"<div style='margin-top: 6px; font-size: 12px;'><strong>Reason for Void:</strong> {WebUtility.HtmlEncode(data.VoidReason)}</div>");
                }
                if (data.VoidedAtUtc.HasValue)
                {
                    sb.AppendLine($"<div style='font-size: 11px; color: #721c24; margin-top: 2px;'>Voided at: {FormatUtcTimestamp(data.VoidedAtUtc.Value)}</div>");
                }
                sb.AppendLine("</div>");
            }

            // Header
            string headerClass = data.IsVoided ? "header voided" : "header";
            string brandClass = data.IsVoided ? "brand-title voided" : "brand-title";
            sb.AppendLine($"<div class='{headerClass}'>");
            sb.AppendLine("  <div class='header-left'>");
            sb.AppendLine($"    <div class='{brandClass}'>{WebUtility.HtmlEncode(business.Name)}</div>");
            string subHtml = RenderBrandSub(business);
            if (!string.IsNullOrWhiteSpace(subHtml))
            {
                sb.AppendLine($"    <div class='brand-sub'>{subHtml}</div>");
            }
            sb.AppendLine("  </div>");
            sb.AppendLine("  <div class='header-right'>");
            sb.AppendLine("    <div class='doc-title'>Payment Receipt</div>");
            sb.AppendLine($"    <div class='doc-meta'><strong>Receipt Reference:</strong> {WebUtility.HtmlEncode(data.ReceiptReference)}</div>");
            sb.AppendLine($"    <div class='doc-meta'><strong>Payment Date:</strong> {FormatUtcTimestamp(data.PaymentDate)}</div>");
            sb.AppendLine($"    <div class='doc-meta'><strong>Job Order:</strong> {crm.domain.entities.RecordReference.JobOrder(data.JobOrderId)} (JOB-{data.JobOrderId:D4})</div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("</div>");

            // Customer and Job Details
            sb.AppendLine("<table class='info-table'>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='info-label'>Customer:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.CustomerName)}</strong></td>");
            sb.AppendLine("    <td class='info-label'>Payment Method:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.PaymentMethod)}</strong></td>");
            sb.AppendLine("  </tr>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='info-label'>Vehicle:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.VehicleDetails)}</strong></td>");
            sb.AppendLine("    <td class='info-label'>Payment Category:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(data.PaymentType)}</strong></td>");
            sb.AppendLine("  </tr>");

            // Cashier Attribution & Printed By
            string recordedText = string.IsNullOrWhiteSpace(data.RecordedBy) ? "Not recorded" : data.RecordedBy;
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='info-label'>Recorded By:</td>");
            sb.AppendLine($"    <td class='info-val'><strong>{WebUtility.HtmlEncode(recordedText)}</strong></td>");
            sb.AppendLine("    <td class='info-label'>Printed By:</td>");
            string printedText = string.IsNullOrWhiteSpace(data.PrintedBy) ? "System Viewer" : data.PrintedBy;
            sb.AppendLine($"    <td class='info-val'>{WebUtility.HtmlEncode(printedText)}</td>");
            sb.AppendLine("  </tr>");
            sb.AppendLine("</table>");

            // Highlight of Amount Received for this individual payment
            string hlClass = data.IsVoided ? "payment-highlight voided" : "payment-highlight";
            string amtClass = data.IsVoided ? "hl-amount voided" : "hl-amount";
            sb.AppendLine($"<div class='{hlClass}'>");
            sb.AppendLine("  <div class='hl-cell'>");
            sb.AppendLine("    <div class='hl-label'>Amount Received (This Payment)</div>");
            sb.AppendLine($"    <div class='{amtClass}'>PHP {data.AmountReceived:N2}</div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("  <div class='hl-cell' style='text-align: right;'>");
            sb.AppendLine($"    <div class='hl-label'>Receipt Status</div>");
            sb.AppendLine($"    <div style='font-size: 16px; font-weight: bold; color: {(data.IsVoided ? "#dc3545" : "#28a745")};'>{(data.IsVoided ? "VOIDED" : "VALID &amp; RECORDED")}</div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("</div>");

            // Current Billing Summary
            string secClass = data.IsVoided ? "section-title voided" : "section-title";
            sb.AppendLine($"<div class='{secClass}'>Current Job Billing Summary (Calculated at {FormatUtcTimestamp(data.CalculatedAtUtc)})</div>");
            sb.AppendLine("<table class='summary-table'>");
            if (!string.IsNullOrWhiteSpace(data.HistoricalQualification))
                sb.AppendLine($"<tr><td colspan='2'>{WebUtility.HtmlEncode(data.HistoricalQualification)}</td></tr>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='summary-label'>Recorded Job Total:</td>");
            string estCostDisp = data.TotalEstimatedCost.HasValue
                ? "PHP " + data.TotalEstimatedCost.Value.ToString("N2", CultureInfo.InvariantCulture)
                : "Pending Approved Estimate";
            sb.AppendLine($"    <td class='summary-val'>{WebUtility.HtmlEncode(estCostDisp)}</td>");
            sb.AppendLine("  </tr>");
            if (data.PromoDiscount > 0m)
            {
                sb.AppendLine("  <tr>");
                sb.AppendLine("    <td class='summary-label'>Promo Discount Applied:</td>");
                sb.AppendLine($"    <td class='summary-val' style='color: #2563eb; font-weight: bold;'>-PHP {data.PromoDiscount:N2}</td>");
                sb.AppendLine("  </tr>");
            }
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='summary-label'>Total Valid Payments Received to Date:</td>");
            sb.AppendLine($"    <td class='summary-val' style='color: #28a745; font-weight: bold;'>PHP {data.TotalPaid:N2}</td>");
            sb.AppendLine("  </tr>");
            sb.AppendLine("  <tr>");
            sb.AppendLine("    <td class='summary-label'>Current Outstanding Balance Due:</td>");
            string balDisp = data.TotalEstimatedCost.HasValue && data.OutstandingBalance.HasValue
                ? "PHP " + data.OutstandingBalance.Value.ToString("N2", CultureInfo.InvariantCulture)
                : "Unknown until job total is recorded";
            string balColor = (data.OutstandingBalance ?? 0) > 0 ? "#b22222" : "#28a745";
            sb.AppendLine($"    <td class='summary-val' style='color: {balColor}; font-weight: bold;'>{WebUtility.HtmlEncode(balDisp)}</td>");
            sb.AppendLine("  </tr>");

            // Customer Credit
            if (data.TotalEstimatedCost.HasValue && data.CustomerCredit.HasValue && data.CustomerCredit.Value > 0)
            {
                sb.AppendLine("  <tr>");
                sb.AppendLine("    <td class='summary-label'>Customer Credit Available (Overpayment):</td>");
                sb.AppendLine($"    <td class='summary-val' style='color: #0078d7; font-weight: bold;'>PHP {data.CustomerCredit.Value:N2}</td>");
                sb.AppendLine("  </tr>");
            }
            sb.AppendLine("</table>");

            // Disclaimer
            sb.AppendLine("<div class='disclaimer'>");
            sb.AppendLine($"  This document serves as an official acknowledgment of payment receipt for workshop services rendered by {WebUtility.HtmlEncode(business.Name)}.<br/>");
            sb.AppendLine("  Please retain this receipt for warranty claims and vehicle service records. This document is not a tax invoice.");
            sb.AppendLine("</div>");

            // Footer
            sb.AppendLine("<div class='footer'>");
            sb.AppendLine($"  Receipt #{WebUtility.HtmlEncode(data.ReceiptReference)} &bull; Reference &bull; Printed {FormatUtcTimestamp(DateTime.UtcNow)} &bull; {WebUtility.HtmlEncode(business.Name)} CRM");
            sb.AppendLine("</div>");

            sb.AppendLine("</body>");
            sb.AppendLine("</html>");
            return sb.ToString();
        }

        public static string BuildOperationalSummaryReportHtml(System.Text.Json.Nodes.JsonNode summary, BusinessDetails? business = null, string? printedBy = null)
        {
            business ??= new BusinessDetails();
            printedBy = string.IsNullOrWhiteSpace(printedBy) ? "Authorized Workshop Staff" : printedBy.Trim();
            var sb = new StringBuilder();

            var overview = summary["overview"];
            var execution = summary["workshopExecution"];
            var financial = summary["financialSummary"];
            var cs = summary["customerService"] ?? summary["customerExperience"];
            string rangeLabel = summary["rangeLabel"]?.ToString() ?? "";

            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang='en'>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'/>");
            sb.AppendLine("<title>Operational Executive Summary - " + WebUtility.HtmlEncode(business.Name) + "</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("  * { box-sizing: border-box; }");
            sb.AppendLine("  body { font-family: 'Segoe UI', Arial, sans-serif; margin: 0; padding: 24px; color: #1c2638; background-color: #fff; font-size: 13px; line-height: 1.4; }");
            sb.AppendLine("  .header { border-bottom: 2px solid #0078d7; padding-bottom: 12px; margin-bottom: 18px; display: table; width: 100%; }");
            sb.AppendLine("  .header-left { display: table-cell; vertical-align: top; width: 60%; }");
            sb.AppendLine("  .header-right { display: table-cell; vertical-align: top; text-align: right; width: 40%; }");
            sb.AppendLine("  .brand-title { font-size: 22px; font-weight: bold; color: #0078d7; margin: 0; }");
            sb.AppendLine("  .brand-sub { font-size: 11px; color: #555; margin-top: 2px; }");
            sb.AppendLine("  .doc-title { font-size: 16px; font-weight: bold; color: #222; margin: 0; text-transform: uppercase; letter-spacing: 0.5px; }");
            sb.AppendLine("  .doc-meta { font-size: 12px; color: #444; margin-top: 4px; }");
            sb.AppendLine("  .kpi-grid { display: table; width: 100%; border-collapse: separate; border-spacing: 12px; margin-bottom: 18px; }");
            sb.AppendLine("  .kpi-row { display: table-row; }");
            sb.AppendLine("  .kpi-card { display: table-cell; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 4px; padding: 12px 16px; text-align: center; vertical-align: middle; }");
            sb.AppendLine("  .kpi-val { font-size: 22px; font-weight: bold; color: #0f172a; margin-bottom: 4px; }");
            sb.AppendLine("  .kpi-label { font-size: 11px; font-weight: 600; text-transform: uppercase; color: #64748b; letter-spacing: 0.5px; }");
            sb.AppendLine("  .section-title { font-size: 14px; font-weight: bold; background-color: #0078d7; color: white; padding: 6px 10px; margin-top: 16px; margin-bottom: 0; border-radius: 2px 2px 0 0; }");
            sb.AppendLine("  .data-table { width: 100%; border-collapse: collapse; margin-bottom: 18px; }");
            sb.AppendLine("  .data-table th { background-color: #f1f4f8; color: #24292e; font-weight: 600; text-align: left; padding: 8px 10px; border: 1px solid #d1d5da; font-size: 12px; }");
            sb.AppendLine("  .data-table td { padding: 8px 10px; border: 1px solid #e1e4e8; vertical-align: top; }");
            sb.AppendLine("  .data-table tr:nth-child(even) { background-color: #fbfcfd; }");
            sb.AppendLine("  .footer { margin-top: 24px; padding-top: 10px; border-top: 1px solid #d1d5da; font-size: 11px; color: #586069; text-align: center; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");

            // Header
            sb.AppendLine("<div class='header'>");
            sb.AppendLine("  <div class='header-left'>");
            sb.AppendLine($"    <div class='brand-title'>{WebUtility.HtmlEncode(business.Name)}</div>");
            sb.AppendLine($"    <div class='brand-sub'>{RenderBrandSub(business)}</div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("  <div class='header-right'>");
            sb.AppendLine("    <div class='doc-title'>Operational Executive Summary</div>");
            string periodLine = string.IsNullOrWhiteSpace(rangeLabel) ? "" : $"Period: {WebUtility.HtmlEncode(rangeLabel)}<br/>";
            sb.AppendLine($"    <div class='doc-meta'>{periodLine}Generated: {FormatUtcTimestamp(DateTime.UtcNow)}<br/>Report By: {WebUtility.HtmlEncode(printedBy)}</div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("</div>");

            // KPI Grid
            sb.AppendLine("<div class='kpi-grid'>");
            sb.AppendLine("  <div class='kpi-row'>");
            sb.AppendLine($"    <div class='kpi-card'><div class='kpi-val'>{overview?["totalJobOrders"]?.ToString() ?? "0"}</div><div class='kpi-label'>Total Job Orders</div></div>");
            sb.AppendLine($"    <div class='kpi-card'><div class='kpi-val' style='color:#0284c7;'>{overview?["activeJobOrders"]?.ToString() ?? "0"}</div><div class='kpi-label'>Active in Workshop</div></div>");
            sb.AppendLine($"    <div class='kpi-card'><div class='kpi-val' style='color:#16a34a;'>₱{financial?["netCollections"]?.GetValue<decimal>():N2}</div><div class='kpi-label'>Net Collections</div></div>");
            sb.AppendLine($"    <div class='kpi-card'><div class='kpi-val' style='color:#ea580c;'>₱{(financial?["totalReceivables"] ?? financial?["outstandingReceivables"])?.GetValue<decimal>() ?? 0m:N2}</div><div class='kpi-label'>Outstanding Receivables</div></div>");
            sb.AppendLine($"    <div class='kpi-card'><div class='kpi-val' style='color:#8b5cf6;'>{cs?["averageCsatScore"]?.ToString() ?? "5.0"} ⭐</div><div class='kpi-label'>Average CSAT Index</div></div>");
            sb.AppendLine("  </div>");
            sb.AppendLine("</div>");

            // Stage Breakdown Table
            sb.AppendLine("<div class='section-title'>1. Workshop Lifecycle Stage Distribution</div>");
            sb.AppendLine("<table class='data-table'>");
            sb.AppendLine("  <tr><th>Stage</th><th>Active Jobs</th><th>Operational Notes</th></tr>");
            var jobsByStage = overview?["jobsByStage"]?.AsObject();
            if (jobsByStage != null)
            {
                foreach (var kvp in jobsByStage)
                {
                    sb.AppendLine($"  <tr><td><strong>{WebUtility.HtmlEncode(kvp.Key)}</strong></td><td>{kvp.Value?.ToString() ?? "0"}</td><td>Operational stage: {WebUtility.HtmlEncode(kvp.Key)}</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            // Workshop Execution Table
            sb.AppendLine("<div class='section-title'>2. Workshop Execution & Technician Output</div>");
            sb.AppendLine("<table class='data-table'>");
            sb.AppendLine("  <tr><th>Metric</th><th>Value</th><th>Status</th></tr>");
            sb.AppendLine($"  <tr><td>Total Work Tasks</td><td>{execution?["totalTasks"]?.ToString() ?? "0"}</td><td>Tracked across active jobs</td></tr>");
            sb.AppendLine($"  <tr><td>Completed Tasks</td><td>{execution?["completedTasks"]?.ToString() ?? "0"}</td><td>Verified done by technician</td></tr>");
            sb.AppendLine($"  <tr><td>Task Completion Percentage</td><td><strong>{execution?["taskCompletionPercentage"]?.ToString() ?? "0"}%</strong></td><td>Overall throughput</td></tr>");
            sb.AppendLine($"  <tr><td>Average Turnaround Time</td><td>{execution?["averageTurnaroundHours"]?.ToString() ?? "0"} Hours</td><td>From job start to vehicle completion</td></tr>");
            sb.AppendLine("</table>");

            // Financial Breakdown Table
            sb.AppendLine("<div class='section-title'>3. Financial Summary & Collections</div>");
            sb.AppendLine("<table class='data-table'>");
            sb.AppendLine("  <tr><th>Financial Category</th><th>Amount</th><th>Accounting Notes</th></tr>");
            sb.AppendLine($"  <tr><td>Gross Collections (Valid Receipts)</td><td>PHP {financial?["grossCollections"]?.GetValue<decimal>():N2}</td><td>Excludes voided receipts</td></tr>");
            sb.AppendLine($"  <tr><td>Approved Refunds Disbursed</td><td style='color:#dc2626;'>- PHP {(financial?["totalRefunds"] ?? financial?["refundsIssued"])?.GetValue<decimal>() ?? 0m:N2}</td><td>Subtracted from collections</td></tr>");
            sb.AppendLine($"  <tr><td><strong>Net Realized Collections</strong></td><td style='color:#16a34a; font-weight:bold;'>PHP {financial?["netCollections"]?.GetValue<decimal>() ?? 0m:N2}</td><td>Net cash and electronic payments</td></tr>");
            sb.AppendLine($"  <tr><td>Outstanding Active Receivables</td><td style='color:#b91c1c; font-weight:bold;'>PHP {(financial?["totalReceivables"] ?? financial?["outstandingReceivables"])?.GetValue<decimal>() ?? 0m:N2}</td><td>Collectible balances due upon vehicle release</td></tr>");
            sb.AppendLine("</table>");

            // Footer
            sb.AppendLine("<div class='footer'>");
            sb.AppendLine($"  Confidential Operational Report &bull; {WebUtility.HtmlEncode(business.Name)} &bull; Printed {FormatUtcTimestamp(DateTime.UtcNow)} &bull; CRM Platform");
            sb.AppendLine("</div>");

            sb.AppendLine("</body>");
            sb.AppendLine("</html>");
            return sb.ToString();
        }

        public static string BuildFullSystemReportHtml(System.Text.Json.Nodes.JsonNode report, BusinessDetails? business = null, string? printedBy = null)
        {
            business ??= new BusinessDetails();
            printedBy = string.IsNullOrWhiteSpace(printedBy) ? "Authorized Workshop Staff" : printedBy.Trim();
            var pipe = report["crmPipeline"];
            var overview = report["overview"];
            var exec = report["workshopExecution"];
            var fin = report["financialSummary"];
            var loy = report["loyaltyAndExperience"];
            var wf = report["workforce"];
            string rangeLabel = report["rangeLabel"]?.ToString() ?? "All Time";

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'/>");
            sb.AppendLine($"<title>Full System Operational Report - {WebUtility.HtmlEncode(business.Name)}</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',Arial,sans-serif;margin:0;padding:24px;color:#1c2638;background:#fff;font-size:13px;line-height:1.4;} .header{border-bottom:2px solid #0078d7;padding-bottom:12px;margin-bottom:16px;display:table;width:100%;} .header-left{display:table-cell;vertical-align:top;width:58%;} .header-right{display:table-cell;vertical-align:top;text-align:right;width:42%;} .brand-title{font-size:21px;font-weight:bold;color:#0078d7;} .brand-sub{font-size:11px;color:#555;margin-top:2px;} .doc-title{font-size:15px;font-weight:bold;color:#222;text-transform:uppercase;} .doc-meta{font-size:12px;color:#444;margin-top:4px;} .section-title{font-size:13px;font-weight:bold;background:#1e3a5f;color:#fff;padding:6px 10px;margin-top:14px;border-radius:2px 2px 0 0;} .data-table{width:100%;border-collapse:collapse;margin-bottom:14px;} .data-table th{background:#f1f4f8;color:#24292e;font-weight:600;text-align:left;padding:7px 10px;border:1px solid #d1d5da;font-size:12px;} .data-table td{padding:7px 10px;border:1px solid #e1e4e8;} .data-table tr:nth-child(even){background:#fbfcfd;} .footer{margin-top:20px;padding-top:10px;border-top:1px solid #d1d5da;font-size:11px;color:#586069;text-align:center;}</style></head><body>");

            sb.AppendLine("<div class='header'><div class='header-left'>");
            sb.AppendLine($"<div class='brand-title'>{WebUtility.HtmlEncode(business.Name)}</div>");
            sb.AppendLine($"<div class='brand-sub'>{RenderBrandSub(business)}</div></div>");
            sb.AppendLine("<div class='header-right'><div class='doc-title'>Full System Operational Report</div>");
            sb.AppendLine($"<div class='doc-meta'>Period: {WebUtility.HtmlEncode(rangeLabel)}<br/>Generated: {FormatUtcTimestamp(DateTime.UtcNow)}<br/>Report By: {WebUtility.HtmlEncode(printedBy)}</div></div></div>");

            sb.AppendLine("<div class='section-title'>1. CRM, Leads &amp; Appointment Pipeline</div><table class='data-table'><tr><th>Metric</th><th>Count / Value</th><th>Notes</th></tr>");
            sb.AppendLine($"<tr><td>Registered Active Customers</td><td><strong>{pipe?["totalCustomers"] ?? 0}</strong></td><td>Active customer directory</td></tr>");
            sb.AppendLine($"<tr><td>Registered Vehicles</td><td><strong>{pipe?["totalVehicles"] ?? 0}</strong></td><td>Customer vehicles on record</td></tr>");
            sb.AppendLine($"<tr><td>Leads &amp; Inquiries</td><td>{pipe?["totalInquiries"] ?? 0} ({pipe?["convertedInquiries"] ?? 0} converted &bull; {pipe?["inquiryConversionPct"] ?? 0}%)</td><td>Omnichannel inquiry conversion</td></tr>");
            sb.AppendLine($"<tr><td>Scheduled Appointments</td><td>{pipe?["totalAppointments"] ?? 0} ({pipe?["checkedInAppointments"] ?? 0} checked in / completed)</td><td>Bay &amp; advisor scheduling</td></tr></table>");

            sb.AppendLine("<div class='section-title'>2. Workshop Lifecycle &amp; Execution</div><table class='data-table'><tr><th>Metric</th><th>Value</th><th>Notes</th></tr>");
            sb.AppendLine($"<tr><td>Job Orders</td><td><strong>{overview?["totalJobOrders"] ?? 0}</strong> total ({overview?["activeJobOrders"] ?? 0} active, {overview?["completedJobOrders"] ?? 0} completed, {overview?["cancelledJobOrders"] ?? 0} cancelled)</td><td>End-to-end job volume</td></tr>");
            sb.AppendLine($"<tr><td>Service Tasks</td><td>{exec?["completedTasks"] ?? 0} / {exec?["totalTasks"] ?? 0} ({exec?["taskCompletionPercentage"] ?? 0}%)</td><td>Mechanic &amp; detailer execution</td></tr>");
            sb.AppendLine($"<tr><td>Average Turnaround</td><td>{exec?["averageTurnaroundHours"] ?? 0} Hours</td><td>Intake to completion</td></tr></table>");

            sb.AppendLine("<div class='section-title'>3. Financials, Refunds &amp; Insurance</div><table class='data-table'><tr><th>Category</th><th>Amount / Count</th><th>Notes</th></tr>");
            sb.AppendLine($"<tr><td>Gross Collections</td><td>PHP {fin?["grossCollections"]?.GetValue<decimal>() ?? 0m:N2}</td><td>Valid non-voided payments</td></tr>");
            sb.AppendLine($"<tr><td>Refunds Issued</td><td style='color:#dc2626;'>- PHP {fin?["refundsIssued"]?.GetValue<decimal>() ?? 0m:N2}</td><td>Approved customer refunds</td></tr>");
            sb.AppendLine($"<tr><td><strong>Net Collections</strong></td><td style='color:#16a34a;font-weight:bold;'>PHP {fin?["netCollections"]?.GetValue<decimal>() ?? 0m:N2}</td><td>Realized revenue</td></tr>");
            sb.AppendLine($"<tr><td>Outstanding Receivables</td><td style='color:#b91c1c;font-weight:bold;'>PHP {fin?["outstandingReceivables"]?.GetValue<decimal>() ?? 0m:N2}</td><td>Unpaid balance on active jobs</td></tr>");
            sb.AppendLine($"<tr><td>Insurance Claims</td><td>{fin?["approvedInsuranceClaims"] ?? 0} / {fin?["totalInsuranceClaims"] ?? 0} approved (PHP {fin?["approvedInsurerCoverage"]?.GetValue<decimal>() ?? 0m:N2})</td><td>Insurer-covered responsibility</td></tr></table>");

            sb.AppendLine("<div class='section-title'>4. Loyalty, Promotions &amp; Customer Experience</div><table class='data-table'><tr><th>Metric</th><th>Value</th><th>Notes</th></tr>");
            sb.AppendLine($"<tr><td>Active Promotions &amp; Redemptions</td><td>{loy?["activePromotions"] ?? 0} active &bull; {loy?["promoRedemptions"] ?? 0} redemptions (PHP {loy?["totalPromoDiscounts"]?.GetValue<decimal>() ?? 0m:N2} saved)</td><td>Campaign utilization</td></tr>");
            sb.AppendLine($"<tr><td>Customer Satisfaction (CSAT)</td><td><strong>{loy?["averageCsatScore"] ?? 5.0} / 5.0</strong> ({loy?["feedbackCount"] ?? 0} ratings)</td><td>Post-service feedback</td></tr>");
            sb.AppendLine($"<tr><td>Complaints</td><td>{loy?["openComplaints"] ?? 0} open / {loy?["totalComplaints"] ?? 0} total</td><td>Escalation &amp; resolution tracking</td></tr></table>");

            sb.AppendLine("<div class='section-title'>5. Workforce &amp; Branch Coverage</div><table class='data-table'><tr><th>Resource</th><th>Active Count</th><th>Notes</th></tr>");
            sb.AppendLine($"<tr><td>Active Staff &amp; Technicians</td><td>{wf?["activeStaffCount"] ?? 0}</td><td>Login-backed &amp; shared-bay roster</td></tr>");
            sb.AppendLine($"<tr><td>Active Branches</td><td>{wf?["activeBranchesCount"] ?? 0}</td><td>Tenant branch locations</td></tr></table>");

            var stats = report["statistics"];
            if (stats != null)
            {
                var ts = stats["ticketStats"];
                var tat = stats["turnaroundStats"];
                var anom = stats["anomalies"];
                string engine = WebUtility.HtmlEncode(stats["dataFrameEngine"]?.ToString() ?? "Microsoft.Data.Analysis");
                sb.AppendLine($"<div class='section-title'>6. Statistical Analytics ({engine})</div><table class='data-table'><tr><th>Metric</th><th>Value</th><th>Spread / Notes</th></tr>");
                sb.AppendLine($"<tr><td>Payment Ticket Size</td><td>Mean PHP {ts?["mean"]?.GetValue<double>() ?? 0:N2} &bull; Median PHP {ts?["median"]?.GetValue<double>() ?? 0:N2}</td><td>Min PHP {ts?["min"]?.GetValue<double>() ?? 0:N2} &bull; Max PHP {ts?["max"]?.GetValue<double>() ?? 0:N2} &bull; StdDev PHP {ts?["stdDev"]?.GetValue<double>() ?? 0:N2}</td></tr>");
                sb.AppendLine($"<tr><td>Workshop Turnaround</td><td>Mean {tat?["meanHours"]?.GetValue<double>() ?? 0:0.#}h &bull; Median {tat?["medianHours"]?.GetValue<double>() ?? 0:0.#}h &bull; P90 {tat?["p90Hours"]?.GetValue<double>() ?? 0:0.#}h</td><td>Min {tat?["minHours"]?.GetValue<double>() ?? 0:0.#}h &bull; Max {tat?["maxHours"]?.GetValue<double>() ?? 0:0.#}h</td></tr>");
                sb.AppendLine($"<tr><td>Detected Outliers</td><td colspan='2'>{WebUtility.HtmlEncode(anom?["summary"]?.ToString() ?? "No statistical outliers detected.")}</td></tr></table>");
            }

            sb.AppendLine($"<div class='footer'>Full System Operational Report &bull; {WebUtility.HtmlEncode(business.Name)} &bull; Printed {FormatUtcTimestamp(DateTime.UtcNow)}</div></body></html>");
            return sb.ToString();
        }

        public static string BuildPlatformSummaryReportHtml(System.Text.Json.Nodes.JsonObject report, string generatedBy)
        {
            var totals = report["platformTotals"]?.AsObject();
            var rows = report["tenantSummaries"]?.AsArray();
            var adoption = report["moduleAdoption"]?.AsArray();
            string rangeLabel = report["rangeLabel"]?.ToString() ?? "Last 30 Days";

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'/>");
            sb.AppendLine("<title>Platform-Wide SuperAdmin Summary Report</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',Arial,sans-serif;margin:24px;color:#1e293b;font-size:13px;} h1{margin:0;color:#142235;font-size:20px;} .meta{color:#64748b;margin:4px 0 16px;} .kpi-row{display:flex;gap:10px;margin-bottom:18px;} .kpi{flex:1;border:1px solid #cbd5e1;border-radius:6px;padding:10px;background:#f8fafc;} .kpi .lbl{font-size:11px;color:#64748b;text-transform:uppercase;font-weight:bold;} .kpi .val{font-size:18px;font-weight:bold;color:#0f172a;margin-top:4px;} h2{font-size:14px;color:#1e3a5f;border-bottom:2px solid #1e3a5f;padding-bottom:4px;margin-top:20px;} table{width:100%;border-collapse:collapse;margin-top:8px;} th,td{border:1px solid #cbd5e1;padding:7px 9px;text-align:left;font-size:12px;} th{background:#1e3a5f;color:#fff;} tr:nth-child(even){background:#f8fafc;} .footer{margin-top:24px;font-size:11px;color:#64748b;text-align:center;}</style></head><body>");
            sb.AppendLine("<h1>RevCare Auto Hub CRM — Platform-Wide Summary Report (As a Whole)</h1>");
            sb.AppendLine($"<div class='meta'>Period: <strong>{WebUtility.HtmlEncode(rangeLabel)}</strong> &bull; Generated by: <strong>{WebUtility.HtmlEncode(generatedBy)}</strong> &bull; {FormatUtcTimestamp(DateTime.UtcNow)}</div>");

            sb.AppendLine("<div class='kpi-row'>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Total Tenants</div><div class='val'>{totals?["totalTenants"]} ({totals?["readyTenants"]} Ready)</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Reachable DBs</div><div class='val'>{totals?["reachableDatabases"]}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Active Staff</div><div class='val'>{totals?["totalActiveStaff"]}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Total Job Orders</div><div class='val'>{totals?["totalJobOrders"]}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Net Collections</div><div class='val'>PHP {totals?["totalNetCollections"]?.GetValue<decimal>() ?? 0m:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Avg CSAT</div><div class='val'>{totals?["averageCsatPct"]}%</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>1. Per-Tenant Comparison</h2><table><tr><th>Tenant</th><th>Plan</th><th>Status</th><th>DB Health</th><th>Staff</th><th>Customers</th><th>Jobs</th><th>Completion</th><th>Net Collections</th><th>CSAT</th><th>Open Complaints</th></tr>");
            if (rows != null)
            {
                foreach (var item in rows)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject r) continue;
                    string health = (r["dbReachable"]?.GetValue<bool>() ?? false) ? "Connected" : "Unreachable";
                    sb.AppendLine($"<tr><td><strong>{WebUtility.HtmlEncode(r["displayName"]?.ToString())}</strong> ({WebUtility.HtmlEncode(r["tenantId"]?.ToString())})</td><td>{WebUtility.HtmlEncode(r["planId"]?.ToString())}</td><td>{WebUtility.HtmlEncode(r["status"]?.ToString())}</td><td>{health}</td><td>{r["activeStaffCount"]}</td><td>{r["customerCount"]}</td><td>{r["jobOrderCount"]}</td><td>{r["completionRatePct"]}%</td><td>PHP {r["netCollections"]?.GetValue<decimal>() ?? 0m:N2}</td><td>{r["csatPct"]}%</td><td>{r["openComplaints"]}</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>2. Module Adoption Across Tenants</h2><table><tr><th>Module</th><th>Implemented</th><th>Enabled Tenants</th><th>Adoption %</th></tr>");
            if (adoption != null)
            {
                foreach (var item in adoption)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject m) continue;
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(m["displayName"]?.ToString())}</td><td>{((m["isImplemented"]?.GetValue<bool>() ?? false) ? "Yes" : "Coming Soon")}</td><td>{m["enabledTenants"]} / {m["totalTenants"]}</td><td>{m["adoptionPct"]}%</td></tr>");
                }
            }
            sb.AppendLine("</table>");
            sb.AppendLine("<div class='footer'>SuperAdmin Technical &amp; Platform Governance Report &bull; RevCare Auto Hub CRM</div></body></html>");
            return sb.ToString();
        }

        public static string BuildSingleTenantAdminReportHtml(System.Text.Json.Nodes.JsonObject report, string generatedBy)
        {
            var t = report["tenant"]?.AsObject();
            var tel = report["telemetry"]?.AsObject();
            var mods = report["moduleStatus"]?.AsArray();
            var feats = report["featureStatus"]?.AsArray();
            var roles = report["roleBreakdown"]?.AsArray();
            string rangeLabel = report["rangeLabel"]?.ToString() ?? "Last 30 Days";

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'/>");
            sb.AppendLine($"<title>Tenant Governance Report - {WebUtility.HtmlEncode(t?["displayName"]?.ToString())}</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',Arial,sans-serif;margin:24px;color:#1e293b;font-size:13px;} h1{margin:0;color:#142235;font-size:20px;} .meta{color:#64748b;margin:4px 0 16px;} .kpi-row{display:flex;gap:10px;margin-bottom:18px;} .kpi{flex:1;border:1px solid #cbd5e1;border-radius:6px;padding:10px;background:#f8fafc;} .kpi .lbl{font-size:11px;color:#64748b;text-transform:uppercase;font-weight:bold;} .kpi .val{font-size:17px;font-weight:bold;color:#0f172a;margin-top:4px;} h2{font-size:14px;color:#1e3a5f;border-bottom:2px solid #1e3a5f;padding-bottom:4px;margin-top:20px;} table{width:100%;border-collapse:collapse;margin-top:8px;} th,td{border:1px solid #cbd5e1;padding:7px 9px;text-align:left;font-size:12px;} th{background:#1e3a5f;color:#fff;} tr:nth-child(even){background:#f8fafc;} .footer{margin-top:24px;font-size:11px;color:#64748b;text-align:center;}</style></head><body>");
            sb.AppendLine($"<h1>Tenant Report: {WebUtility.HtmlEncode(t?["displayName"]?.ToString())} ({WebUtility.HtmlEncode(t?["tenantId"]?.ToString())})</h1>");
            sb.AppendLine($"<div class='meta'>Period: <strong>{WebUtility.HtmlEncode(rangeLabel)}</strong> &bull; Plan: <strong>{WebUtility.HtmlEncode(t?["currentPlanId"]?.ToString())}</strong> &bull; Status: <strong>{WebUtility.HtmlEncode(t?["status"]?.ToString())}</strong> &bull; DB: <strong>{((tel?["dbReachable"]?.GetValue<bool>() ?? false) ? "Connected" : "Unreachable")}</strong> &bull; Generated by {WebUtility.HtmlEncode(generatedBy)} at {FormatUtcTimestamp(DateTime.UtcNow)}</div>");

            sb.AppendLine("<div class='kpi-row'>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Active Staff</div><div class='val'>{tel?["activeStaffCount"]}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Customers</div><div class='val'>{tel?["customerCount"]}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Job Orders</div><div class='val'>{tel?["jobOrderCount"]} ({tel?["completionRatePct"]}% Done)</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Net Collections</div><div class='val'>PHP {tel?["netCollections"]?.GetValue<decimal>() ?? 0m:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>CSAT Score</div><div class='val'>{tel?["csatPct"]}%</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Open Complaints</div><div class='val'>{tel?["openComplaints"]}</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>1. Staff Distribution by Role</h2><table><tr><th>Role</th><th>Active Accounts</th></tr>");
            if (roles != null)
            {
                foreach (var item in roles)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject ro) continue;
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(ro["role"]?.ToString())}</td><td>{ro["count"]}</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>2. Module Access Matrix</h2><table><tr><th>Module</th><th>Status</th><th>Last Updated By</th><th>Reason</th></tr>");
            if (mods != null)
            {
                foreach (var item in mods)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject m) continue;
                    string st = (m["isEnabled"]?.GetValue<bool>() ?? false) ? "Enabled" : "Disabled";
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(m["displayName"]?.ToString())}</td><td>{st}</td><td>{WebUtility.HtmlEncode(m["updatedBy"]?.ToString())}</td><td>{WebUtility.HtmlEncode(m["reason"]?.ToString())}</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>3. Button / Feature Access Matrix</h2><table><tr><th>Feature / Button</th><th>Module</th><th>Status</th><th>Reason</th></tr>");
            if (feats != null)
            {
                foreach (var item in feats)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject f) continue;
                    string st = (f["isEnabled"]?.GetValue<bool>() ?? true) ? "ON" : "OFF";
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(f["displayName"]?.ToString())}</td><td>{WebUtility.HtmlEncode(f["moduleId"]?.ToString())}</td><td>{st}</td><td>{WebUtility.HtmlEncode(f["reason"]?.ToString())}</td></tr>");
                }
            }
            sb.AppendLine("</table>");
            sb.AppendLine("<div class='footer'>SuperAdmin Per-Tenant Governance Report &bull; RevCare Auto Hub CRM</div></body></html>");
            return sb.ToString();
        }

        public static string BuildPlatformSubscriptionReportHtml(System.Text.Json.Nodes.JsonObject overview, string generatedBy)
        {
            var kpis = overview["kpis"]?.AsObject();
            var subs = overview["subscribers"]?.AsArray();
            var plans = overview["planBreakdown"]?.AsArray();
            var pays = overview["payments"]?.AsArray();

            decimal mrr = kpis?["mrr"]?.GetValue<decimal>() ?? 0m;
            decimal arr = kpis?["arr"]?.GetValue<decimal>() ?? 0m;
            decimal collected = kpis?["totalCollectedIncome"]?.GetValue<decimal>() ?? 0m;
            int activeSubs = kpis?["activeSubscribers"]?.GetValue<int>() ?? 0;
            int totalTenants = kpis?["totalTenants"]?.GetValue<int>() ?? 0;

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'/>");
            sb.AppendLine("<title>SuperAdmin Platform Subscriptions &amp; Income Report</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',Arial,sans-serif;margin:24px;color:#1e293b;font-size:13px;} h1{margin:0;color:#142235;font-size:20px;} .meta{color:#64748b;margin:4px 0 16px;} .kpi-row{display:flex;gap:10px;margin-bottom:18px;} .kpi{flex:1;border:1px solid #cbd5e1;border-radius:6px;padding:10px;background:#f8fafc;} .kpi .lbl{font-size:11px;color:#64748b;text-transform:uppercase;font-weight:bold;} .kpi .val{font-size:18px;font-weight:bold;color:#0f172a;margin-top:4px;} h2{font-size:14px;color:#1e3a5f;border-bottom:2px solid #1e3a5f;padding-bottom:4px;margin-top:20px;} table{width:100%;border-collapse:collapse;margin-top:8px;} th,td{border:1px solid #cbd5e1;padding:7px 9px;text-align:left;font-size:12px;} th{background:#1e3a5f;color:#fff;} tr:nth-child(even){background:#f8fafc;} .footer{margin-top:24px;font-size:11px;color:#64748b;text-align:center;}</style></head><body>");
            sb.AppendLine("<h1>RevCare Auto Hub CRM — SuperAdmin Subscriptions &amp; Income Report</h1>");
            sb.AppendLine($"<div class='meta'>Scope: <strong>Whole Platform (All Subscribers)</strong> &bull; Generated by: <strong>{WebUtility.HtmlEncode(generatedBy)}</strong> &bull; {FormatUtcTimestamp(DateTime.UtcNow)}</div>");

            sb.AppendLine("<div class='kpi-row'>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Monthly Recurring Revenue</div><div class='val'>PHP {mrr:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Annual Run Rate</div><div class='val'>PHP {arr:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Total Collected Income</div><div class='val'>PHP {collected:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Active Paid Subscribers</div><div class='val'>{activeSubs} / {totalTenants}</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>1. Active &amp; Provisioned Subscribers (Per Tenant)</h2><table><tr><th>Tenant ID</th><th>Subscriber</th><th>Code</th><th>Plan</th><th>Cycle</th><th>Monthly Rate</th><th>Status</th><th>Renewal Date</th><th>Total Paid</th></tr>");
            if (subs != null)
            {
                foreach (var item in subs)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject s) continue;
                    string renewal = s["endDateUtc"] != null && DateTime.TryParse(s["endDateUtc"]!.ToString(), out var rdt) ? rdt.ToLocalTime().ToString("yyyy-MM-dd") : "Auto-Monthly";
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(s["tenantId"]?.ToString())}</td><td><strong>{WebUtility.HtmlEncode(s["displayName"]?.ToString())}</strong></td><td>{WebUtility.HtmlEncode(s["companyCode"]?.ToString())}</td><td>{WebUtility.HtmlEncode(s["planId"]?.ToString())} ({WebUtility.HtmlEncode(s["planName"]?.ToString())})</td><td>{WebUtility.HtmlEncode(s["billingCycle"]?.ToString())}</td><td>PHP {s["monthlyRate"]?.GetValue<decimal>() ?? 0m:N2}</td><td>{WebUtility.HtmlEncode(s["subscriptionStatus"]?.ToString())}</td><td>{renewal}</td><td>PHP {s["totalPaid"]?.GetValue<decimal>() ?? 0m:N2}</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>2. Plan Pricing &amp; Revenue Breakdown</h2><table><tr><th>Plan</th><th>Monthly Price</th><th>Subscribers</th><th>MRR</th><th>Collected Total</th></tr>");
            if (plans != null)
            {
                foreach (var item in plans)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject p) continue;
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(p["planId"]?.ToString())}</td><td>PHP {p["monthlyPrice"]?.GetValue<decimal>() ?? 0m:N2}</td><td>{p["subscriberCount"]}</td><td>PHP {p["monthlyRevenue"]?.GetValue<decimal>() ?? 0m:N2}</td><td>PHP {p["collectedTotal"]?.GetValue<decimal>() ?? 0m:N2}</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<h2>3. SuperAdmin Income Ledger (Subscription Payments)</h2><table><tr><th>Ref No</th><th>Subscriber</th><th>Plan</th><th>Cycle</th><th>Amount Paid</th><th>Method</th><th>Paid Date</th><th>Recorded By</th></tr>");
            if (pays != null)
            {
                foreach (var item in pays)
                {
                    if (item is not System.Text.Json.Nodes.JsonObject p) continue;
                    string paidDate = p["paidAtUtc"] != null && DateTime.TryParse(p["paidAtUtc"]!.ToString(), out var pdt) ? pdt.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "";
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(p["referenceNo"]?.ToString())}</td><td>{WebUtility.HtmlEncode(p["tenantName"]?.ToString())}</td><td>{WebUtility.HtmlEncode(p["planId"]?.ToString())}</td><td>{WebUtility.HtmlEncode(p["billingCycle"]?.ToString())}</td><td>PHP {p["amountPaid"]?.GetValue<decimal>() ?? 0m:N2}</td><td>{WebUtility.HtmlEncode(p["paymentMethod"]?.ToString())}</td><td>{paidDate}</td><td>{WebUtility.HtmlEncode(p["recordedBy"]?.ToString())}</td></tr>");
                }
            }
            sb.AppendLine("</table>");
            sb.AppendLine("<div class='footer'>SuperAdmin Subscription &amp; Revenue Report &bull; RevCare Auto Hub CRM</div></body></html>");
            return sb.ToString();
        }

        public static string BuildSingleTenantSubscriptionReportHtml(
            System.Text.Json.Nodes.JsonObject subscriber,
            IReadOnlyList<System.Text.Json.Nodes.JsonObject> payments,
            decimal platformTotalCollected,
            string generatedBy)
        {
            string tid = subscriber["tenantId"]?.ToString() ?? "";
            string name = subscriber["displayName"]?.ToString() ?? tid;
            string code = subscriber["companyCode"]?.ToString() ?? "";
            string plan = $"{subscriber["planId"]} — {subscriber["planName"]}";
            string cycle = subscriber["billingCycle"]?.ToString() ?? "Monthly";
            string status = subscriber["subscriptionStatus"]?.ToString() ?? "";
            decimal monthlyRate = subscriber["monthlyRate"]?.GetValue<decimal>() ?? 0m;
            decimal totalPaid = subscriber["totalPaid"]?.GetValue<decimal>() ?? 0m;
            double sharePct = platformTotalCollected > 0m ? Math.Round((double)(totalPaid / platformTotalCollected * 100m), 1) : 0.0;
            string start = subscriber["startDateUtc"] != null && DateTime.TryParse(subscriber["startDateUtc"]!.ToString(), out var sdt) ? sdt.ToLocalTime().ToString("yyyy-MM-dd") : "";
            string renewal = subscriber["endDateUtc"] != null && DateTime.TryParse(subscriber["endDateUtc"]!.ToString(), out var rdt) ? rdt.ToLocalTime().ToString("yyyy-MM-dd") : "Auto-Monthly";

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'/>");
            sb.AppendLine($"<title>Tenant Subscription Statement - {WebUtility.HtmlEncode(name)}</title>");
            sb.AppendLine("<style>body{font-family:'Segoe UI',Arial,sans-serif;margin:24px;color:#1e293b;font-size:13px;} h1{margin:0;color:#142235;font-size:20px;} .meta{color:#64748b;margin:4px 0 16px;} .kpi-row{display:flex;gap:10px;margin-bottom:18px;} .kpi{flex:1;border:1px solid #cbd5e1;border-radius:6px;padding:10px;background:#f8fafc;} .kpi .lbl{font-size:11px;color:#64748b;text-transform:uppercase;font-weight:bold;} .kpi .val{font-size:17px;font-weight:bold;color:#0f172a;margin-top:4px;} h2{font-size:14px;color:#1e3a5f;border-bottom:2px solid #1e3a5f;padding-bottom:4px;margin-top:20px;} table{width:100%;border-collapse:collapse;margin-top:8px;} th,td{border:1px solid #cbd5e1;padding:7px 9px;text-align:left;font-size:12px;} th{background:#1e3a5f;color:#fff;} tr:nth-child(even){background:#f8fafc;} .footer{margin-top:24px;font-size:11px;color:#64748b;text-align:center;}</style></head><body>");
            sb.AppendLine($"<h1>Tenant Subscription &amp; Billing Statement: {WebUtility.HtmlEncode(name)} ({WebUtility.HtmlEncode(tid)})</h1>");
            sb.AppendLine($"<div class='meta'>Code: <strong>{WebUtility.HtmlEncode(code)}</strong> &bull; Plan: <strong>{WebUtility.HtmlEncode(plan)}</strong> &bull; Status: <strong>{WebUtility.HtmlEncode(status)}</strong> &bull; Start: <strong>{start}</strong> &bull; Renewal: <strong>{renewal}</strong> &bull; Generated by {WebUtility.HtmlEncode(generatedBy)} at {FormatUtcTimestamp(DateTime.UtcNow)}</div>");

            sb.AppendLine("<div class='kpi-row'>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Current Monthly Rate</div><div class='val'>PHP {monthlyRate:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Billing Cycle</div><div class='val'>{WebUtility.HtmlEncode(cycle)}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Total Paid to Platform</div><div class='val'>PHP {totalPaid:N2}</div></div>");
            sb.AppendLine($"<div class='kpi'><div class='lbl'>Platform Income Share</div><div class='val'>{sharePct:0.#}% ({payments.Count} Payments)</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<h2>1. Subscription Payment History</h2><table><tr><th>Ref No</th><th>Plan</th><th>Cycle</th><th>Amount Paid</th><th>Method</th><th>Paid Date</th><th>Recorded By</th><th>Notes</th></tr>");
            if (payments.Count == 0)
            {
                sb.AppendLine("<tr><td colspan='8'>No recorded subscription payments for this tenant yet.</td></tr>");
            }
            else
            {
                foreach (var p in payments)
                {
                    string paidDate = p["paidAtUtc"] != null && DateTime.TryParse(p["paidAtUtc"]!.ToString(), out var pdt) ? pdt.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "";
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(p["referenceNo"]?.ToString())}</td><td>{WebUtility.HtmlEncode(p["planId"]?.ToString())}</td><td>{WebUtility.HtmlEncode(p["billingCycle"]?.ToString())}</td><td>PHP {p["amountPaid"]?.GetValue<decimal>() ?? 0m:N2}</td><td>{WebUtility.HtmlEncode(p["paymentMethod"]?.ToString())}</td><td>{paidDate}</td><td>{WebUtility.HtmlEncode(p["recordedBy"]?.ToString())}</td><td>{WebUtility.HtmlEncode(p["notes"]?.ToString())}</td></tr>");
                }
            }
            sb.AppendLine("</table>");
            sb.AppendLine("<div class='footer'>SuperAdmin Per-Tenant Subscription Statement &bull; RevCare Auto Hub CRM</div></body></html>");
            return sb.ToString();
        }

        public static string BuildTermsPolicyHtml(string tenantDisplayName, System.Text.Json.Nodes.JsonObject policy, string printedBy)
        {
            string biz = string.IsNullOrWhiteSpace(tenantDisplayName) ? "RevCare Auto Hub" : tenantDisplayName.Trim();
            string ver = policy["version"]?.ToString() ?? "v1.0";
            string title = policy["title"]?.ToString() ?? "Standard Workshop Terms & Conditions";
            bool isAct = policy["isActive"]?.GetValue<bool>() ?? false;
            string statusText = isAct ? "ACTIVE POLICY" : "ARCHIVED VERSION";
            string published = "Default Policy";
            if (DateTime.TryParse(policy["publishedAtUtc"]?.ToString(), out var dtUtc))
                published = dtUtc.ToLocalTime().ToString("dd MMM yyyy, h:mm tt");

            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'/>");
            sb.AppendLine($"<title>{WebUtility.HtmlEncode(title)} ({WebUtility.HtmlEncode(ver)})</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("  * { box-sizing: border-box; }");
            sb.AppendLine("  body { font-family: 'Segoe UI', Arial, sans-serif; margin: 28px; color: #1e293b; font-size: 13.5px; line-height: 1.55; }");
            sb.AppendLine("  .doc-header { border-bottom: 3px solid #1e3a5f; padding-bottom: 14px; margin-bottom: 18px; display: table; width: 100%; }");
            sb.AppendLine("  .h-left { display: table-cell; vertical-align: top; width: 65%; }");
            sb.AppendLine("  .h-right { display: table-cell; vertical-align: top; text-align: right; width: 35%; }");
            sb.AppendLine("  .biz { font-size: 20px; font-weight: bold; color: #1e3a5f; margin: 0 0 4px; }");
            sb.AppendLine("  .policy-title { font-size: 15px; font-weight: bold; color: #0f172a; margin: 0; }");
            sb.AppendLine($"  .pill {{ display: inline-block; padding: 3px 10px; border-radius: 12px; font-size: 11px; font-weight: bold; background: {(isAct ? "#dcfce7" : "#f1f5f9")}; color: {(isAct ? "#166534" : "#475569")}; }}");
            sb.AppendLine("  .meta { font-size: 11.5px; color: #64748b; margin-top: 6px; }");
            sb.AppendLine("  .section-bar { background: #1e3a5f; color: #fff; font-weight: bold; padding: 7px 12px; font-size: 13px; border-radius: 3px 3px 0 0; }");
            sb.AppendLine("  .clauses-box { border: 1px solid #cbd5e1; border-top: none; padding: 14px 18px; background: #fff; }");
            sb.AppendLine("  .clause { padding: 8px 0; border-bottom: 1px solid #f1f5f9; }");
            sb.AppendLine("  .clause:last-child { border-bottom: none; }");
            sb.AppendLine("  .ack-box { margin-top: 24px; border: 1px solid #cbd5e1; border-radius: 4px; padding: 14px 18px; background: #f8fafc; page-break-inside: avoid; }");
            sb.AppendLine("  .ack-title { font-size: 12px; font-weight: bold; text-transform: uppercase; color: #1e3a5f; margin-bottom: 8px; }");
            sb.AppendLine("  .sig-row { display: table; width: 100%; margin-top: 22px; }");
            sb.AppendLine("  .sig-col { display: table-cell; width: 33%; padding-right: 18px; }");
            sb.AppendLine("  .sig-line { border-top: 1px solid #334155; padding-top: 4px; font-size: 11px; color: #475569; }");
            sb.AppendLine("  .footer { margin-top: 22px; font-size: 11px; color: #64748b; text-align: center; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<div class='doc-header'>");
            sb.AppendLine($"  <div class='h-left'><div class='biz'>{WebUtility.HtmlEncode(biz)}</div><div class='policy-title'>{WebUtility.HtmlEncode(ver)} &mdash; {WebUtility.HtmlEncode(title)}</div></div>");
            sb.AppendLine($"  <div class='h-right'><span class='pill'>{statusText}</span><div class='meta'>Effective / Published: <strong>{WebUtility.HtmlEncode(published)}</strong><br/>Printed: {FormatUtcTimestamp(DateTime.UtcNow)}<br/>By: {WebUtility.HtmlEncode(printedBy)}</div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='section-bar'>Workshop Terms &amp; Policy Clauses</div>");
            sb.AppendLine("<div class='clauses-box'>");
            var clauses = policy["terms"] as System.Text.Json.Nodes.JsonArray;
            if (clauses == null || clauses.Count == 0)
            {
                sb.AppendLine("  <div class='clause'>No policy clauses recorded.</div>");
            }
            else
            {
                int n = 1;
                foreach (var c in clauses)
                {
                    string raw = c?.ToString() ?? "";
                    string line = System.Text.RegularExpressions.Regex.IsMatch(raw.TrimStart(), @"^\d+\.") ? raw.Trim() : $"{n}. {raw.Trim()}";
                    sb.AppendLine($"  <div class='clause'>{WebUtility.HtmlEncode(line)}</div>");
                    n++;
                }
            }
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='ack-box'>");
            sb.AppendLine($"  <div class='ack-title'>Customer Acknowledgment ({WebUtility.HtmlEncode(ver)})</div>");
            sb.AppendLine("  <div>I acknowledge that I have read, understood, and agreed to the workshop terms and conditions stated above.</div>");
            sb.AppendLine("  <div class='sig-row'><div class='sig-col'><div class='sig-line'>Customer Printed Name</div></div><div class='sig-col'><div class='sig-line'>Customer Signature</div></div><div class='sig-col'><div class='sig-line'>Date / Plate No. / Job Ref</div></div></div>");
            sb.AppendLine("</div>");

            sb.AppendLine($"<div class='footer'>{WebUtility.HtmlEncode(biz)} &bull; Official Workshop Terms &amp; Conditions ({WebUtility.HtmlEncode(ver)})</div>");
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }
    }
}
