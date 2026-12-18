#nullable enable
using crm.domain.entities;
using Microsoft.Data.Analysis;

namespace CRM.api;

public sealed record BiTicketStats(
    int Count,
    double Mean,
    double Median,
    double Min,
    double Max,
    double StdDev);

public sealed record BiTurnaroundStats(
    int Count,
    double MeanHours,
    double MedianHours,
    double P90Hours,
    double MinHours,
    double MaxHours);

public sealed record BiServiceGroupSummary(
    string ServiceName,
    long Count,
    double TotalRevenue);

public sealed record BiRevenueTrendStats(
    string TrendDirection,
    double MovingAverageLatest,
    double NextPeriodForecast,
    IReadOnlyList<double> MovingAverages);

public sealed record BiAnomalyInsights(
    int SlowJobCount,
    double SlowJobThresholdHours,
    int HighTicketCount,
    int LowTicketCount,
    string Summary);

public sealed record BiDataFrameStatistics(
    string DataFrameEngine,
    BiTicketStats TicketStats,
    BiTurnaroundStats TurnaroundStats,
    BiRevenueTrendStats RevenueTrendStats,
    BiAnomalyInsights Anomalies,
    IReadOnlyList<BiServiceGroupSummary> ServiceGroups);

public static class BiDataFrameAnalyticsService
{
    public const string EngineName = "Microsoft.Data.Analysis 0.24.0";

    public static BiDataFrameStatistics ComputeStatistics(
        IReadOnlyCollection<Payment> rangePayments,
        IReadOnlyCollection<JobOrder> rangeJobs,
        IReadOnlyCollection<JobTask> rangeTasks,
        IReadOnlyList<double>? revenueSeries = null)
    {
        var ticketStats = ComputeTicketStats(rangePayments);
        var turnaroundStats = ComputeTurnaroundStats(rangeJobs);
        var trendStats = ComputeRevenueTrendStats(revenueSeries);
        var anomalies = ComputeAnomalies(rangePayments, rangeJobs, ticketStats, turnaroundStats);
        var serviceGroups = ComputeServiceGroups(rangeTasks);

        return new BiDataFrameStatistics(
            DataFrameEngine: EngineName,
            TicketStats: ticketStats,
            TurnaroundStats: turnaroundStats,
            RevenueTrendStats: trendStats,
            Anomalies: anomalies,
            ServiceGroups: serviceGroups);
    }

    private static BiTicketStats ComputeTicketStats(IReadOnlyCollection<Payment> payments)
    {
        if (payments.Count == 0)
            return new BiTicketStats(0, 0, 0, 0, 0, 0);

        var idCol = new PrimitiveDataFrameColumn<int>("JobOrderId", payments.Select(p => p.JobOrderId));
        var amtCol = new PrimitiveDataFrameColumn<double>("AmountPaid", payments.Select(p => (double)p.AmountPaid));
        var df = new DataFrame(idCol, amtCol);

        var col = (PrimitiveDataFrameColumn<double>)df["AmountPaid"];
        double mean = col.Mean();
        double median = col.Median();
        double min = Convert.ToDouble(col.Min() ?? 0.0);
        double max = Convert.ToDouble(col.Max() ?? 0.0);
        double stdDev = ComputeStdDev(col, mean);

        return new BiTicketStats(
            Count: (int)df.Rows.Count,
            Mean: Math.Round(mean, 2),
            Median: Math.Round(median, 2),
            Min: Math.Round(min, 2),
            Max: Math.Round(max, 2),
            StdDev: Math.Round(stdDev, 2));
    }

    private static BiTurnaroundStats ComputeTurnaroundStats(IReadOnlyCollection<JobOrder> jobs)
    {
        var completed = jobs
            .Where(j => j.Status is "Completed" or "Released" && j.TurnaroundHours.HasValue && j.TurnaroundHours.Value >= 0)
            .ToList();

        if (completed.Count == 0)
            return new BiTurnaroundStats(0, 0, 0, 0, 0, 0);

        var idCol = new PrimitiveDataFrameColumn<int>("JobOrderId", completed.Select(j => j.JobOrderId));
        var hrsCol = new PrimitiveDataFrameColumn<double>("TurnaroundHours", completed.Select(j => j.TurnaroundHours!.Value));
        var df = new DataFrame(idCol, hrsCol);

        var sortedDf = df.OrderBy("TurnaroundHours");
        var col = (PrimitiveDataFrameColumn<double>)sortedDf["TurnaroundHours"];

        double mean = col.Mean();
        double median = col.Median();
        double p90 = ComputePercentile(col, 0.90);
        double min = Convert.ToDouble(col.Min() ?? 0.0);
        double max = Convert.ToDouble(col.Max() ?? 0.0);

        return new BiTurnaroundStats(
            Count: (int)df.Rows.Count,
            MeanHours: Math.Round(mean, 1),
            MedianHours: Math.Round(median, 1),
            P90Hours: Math.Round(p90, 1),
            MinHours: Math.Round(min, 1),
            MaxHours: Math.Round(max, 1));
    }

    private static BiRevenueTrendStats ComputeRevenueTrendStats(IReadOnlyList<double>? revenueSeries)
    {
        if (revenueSeries == null || revenueSeries.Count == 0)
            return new BiRevenueTrendStats("Stable", 0, 0, Array.Empty<double>());

        var idxCol = new PrimitiveDataFrameColumn<double>("PeriodIndex", Enumerable.Range(0, revenueSeries.Count).Select(i => (double)i));
        var revCol = new PrimitiveDataFrameColumn<double>("NetRevenue", revenueSeries);
        var df = new DataFrame(idxCol, revCol);

        var rCol = (PrimitiveDataFrameColumn<double>)df["NetRevenue"];
        var movingAvgs = new List<double>();
        for (long i = 0; i < rCol.Length; i++)
        {
            long start = Math.Max(0, i - 2);
            double sum = 0;
            int cnt = 0;
            for (long j = start; j <= i; j++)
            {
                if (rCol[j] is double val) { sum += val; cnt++; }
            }
            movingAvgs.Add(cnt > 0 ? Math.Round(sum / cnt, 2) : 0);
        }

        double latestMa = movingAvgs[^1];
        double forecast = latestMa;
        string direction = "Stable";

        if (revenueSeries.Count >= 2)
        {
            // Simple OLS linear regression slope on the DataFrame columns
            double n = revenueSeries.Count;
            double meanX = ((PrimitiveDataFrameColumn<double>)df["PeriodIndex"]).Mean();
            double meanY = rCol.Mean();
            double num = 0, den = 0;
            for (int i = 0; i < revenueSeries.Count; i++)
            {
                double dx = i - meanX;
                num += dx * (revenueSeries[i] - meanY);
                den += dx * dx;
            }
            double slope = den > 0 ? num / den : 0;
            double intercept = meanY - slope * meanX;
            forecast = Math.Max(0, Math.Round(intercept + slope * n, 2));

            if (meanY > 0)
            {
                double relSlope = slope / meanY;
                direction = relSlope > 0.05 ? "Growing" : relSlope < -0.05 ? "Declining" : "Stable";
            }
        }

        return new BiRevenueTrendStats(direction, latestMa, forecast, movingAvgs);
    }

    private static BiAnomalyInsights ComputeAnomalies(
        IReadOnlyCollection<Payment> payments,
        IReadOnlyCollection<JobOrder> jobs,
        BiTicketStats ticketStats,
        BiTurnaroundStats turnaroundStats)
    {
        double slowThreshold = turnaroundStats.P90Hours > 0 ? turnaroundStats.P90Hours : 0;
        int slowCount = 0;
        if (turnaroundStats.Count >= 5 && slowThreshold > 0)
        {
            slowCount = jobs.Count(j =>
                j.Status is "Completed" or "Released"
                && j.TurnaroundHours.HasValue
                && j.TurnaroundHours.Value > slowThreshold);
        }

        int highTickets = 0;
        int lowTickets = 0;
        if (ticketStats.Count >= 5 && ticketStats.StdDev > 0)
        {
            double highLimit = ticketStats.Mean + 2.0 * ticketStats.StdDev;
            double lowLimit = Math.Max(0, ticketStats.Mean - 2.0 * ticketStats.StdDev);
            foreach (var p in payments)
            {
                double amt = (double)p.AmountPaid;
                if (amt > highLimit) highTickets++;
                else if (amt < lowLimit) lowTickets++;
            }
        }

        string summary = (slowCount == 0 && highTickets == 0 && lowTickets == 0)
            ? "No statistical outliers detected."
            : $"{slowCount} slow job(s) > P90 ({slowThreshold:0.#}h), {highTickets} high-ticket / {lowTickets} low-ticket outlier(s).";

        return new BiAnomalyInsights(slowCount, Math.Round(slowThreshold, 1), highTickets, lowTickets, summary);
    }

    private static IReadOnlyList<BiServiceGroupSummary> ComputeServiceGroups(IReadOnlyCollection<JobTask> tasks)
    {
        if (tasks.Count == 0)
            return Array.Empty<BiServiceGroupSummary>();

        var nameCol = new StringDataFrameColumn("ServiceName", tasks.Select(t =>
            string.IsNullOrWhiteSpace(t.ServiceNameSnapshot) ? t.ServiceId : t.ServiceNameSnapshot!));
        var revCol = new PrimitiveDataFrameColumn<double>("AgreedPrice", tasks.Select(t => (double)(t.AgreedPrice ?? 0m)));
        var df = new DataFrame(nameCol, revCol);

        var groupedCount = df.GroupBy("ServiceName").Count("AgreedPrice");
        var groupedSum = df.GroupBy("ServiceName").Sum("AgreedPrice");

        var countMap = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        for (long i = 0; i < groupedCount.Rows.Count; i++)
        {
            string name = groupedCount.Rows[i][0]?.ToString() ?? "";
            long cnt = Convert.ToInt64(groupedCount.Rows[i][1] ?? 0L);
            countMap[name] = cnt;
        }

        var result = new List<BiServiceGroupSummary>();
        for (long i = 0; i < groupedSum.Rows.Count; i++)
        {
            string name = groupedSum.Rows[i][0]?.ToString() ?? "";
            double sum = Convert.ToDouble(groupedSum.Rows[i][1] ?? 0.0);
            result.Add(new BiServiceGroupSummary(
                ServiceName: name,
                Count: countMap.GetValueOrDefault(name, 0L),
                TotalRevenue: Math.Round(sum, 2)));
        }

        return result
            .OrderByDescending(x => x.Count)
            .ThenByDescending(x => x.TotalRevenue)
            .Take(8)
            .ToList();
    }

    private static double ComputeStdDev(PrimitiveDataFrameColumn<double> col, double mean)
    {
        if (col.Length <= 1) return 0.0;
        double sumSq = 0.0;
        int n = 0;
        for (long i = 0; i < col.Length; i++)
        {
            if (col[i] is double v)
            {
                double diff = v - mean;
                sumSq += diff * diff;
                n++;
            }
        }
        return n <= 1 ? 0.0 : Math.Sqrt(sumSq / n);
    }

    private static double ComputePercentile(PrimitiveDataFrameColumn<double> sortedCol, double percentile)
    {
        if (sortedCol.Length == 0) return 0.0;
        double index = Math.Clamp(percentile, 0.0, 1.0) * (sortedCol.Length - 1);
        long lower = (long)Math.Floor(index);
        long upper = (long)Math.Ceiling(index);
        double lowerVal = sortedCol[lower] ?? 0.0;
        if (lower == upper) return lowerVal;
        double upperVal = sortedCol[upper] ?? 0.0;
        return lowerVal + (upperVal - lowerVal) * (index - lower);
    }

    public static string BuildRevenueInsights(IReadOnlyCollection<Payment> payments, IReadOnlyList<double> netRevenueSeries)
    {
        var t = ComputeTicketStats(payments);
        var tr = ComputeRevenueTrendStats(netRevenueSeries);
        int high = 0, low = 0;
        if (t.Count >= 5 && t.StdDev > 0)
        {
            double hiLim = t.Mean + 2.0 * t.StdDev;
            double loLim = Math.Max(0, t.Mean - 2.0 * t.StdDev);
            foreach (var p in payments)
            {
                double a = (double)p.AmountPaid;
                if (a > hiLim) high++;
                else if (a < loLim) low++;
            }
        }
        return $"Ticket Mean ₱{t.Mean:N0} | Med ₱{t.Median:N0} | SD ₱{t.StdDev:N0} | Min–Max ₱{t.Min:N0}–₱{t.Max:N0}  •  Trend: {tr.TrendDirection} | Next Forecast: ₱{tr.NextPeriodForecast:N0}  •  Outliers: {high + low} ticket(s)";
    }

    public static string BuildServiceDemandInsights(IReadOnlyCollection<JobOrder> jobs, IReadOnlyCollection<JobTask> tasks)
    {
        var tat = ComputeTurnaroundStats(jobs);
        var groups = ComputeServiceGroups(tasks);
        int slow = tat.Count >= 5 && tat.P90Hours > 0
            ? jobs.Count(j => j.Status is "Completed" or "Released" && j.TurnaroundHours.HasValue && j.TurnaroundHours.Value > tat.P90Hours)
            : 0;
        string topSvc = groups.Count > 0 ? $"{groups[0].ServiceName} ({groups[0].Count} tasks, ₱{groups[0].TotalRevenue:N0})" : "None";
        return $"TAT Mean {tat.MeanHours:0.#}h | Med {tat.MedianHours:0.#}h | P90 {tat.P90Hours:0.#}h | Max {tat.MaxHours:0.#}h  •  Slow Outliers (>P90): {slow}  •  Top Grouped Service: {topSvc}";
    }

    public static string BuildRetentionInsights(IReadOnlyList<double> rateSeries)
    {
        if (rateSeries.Count == 0) return "No retention bucket data available.";
        var col = new PrimitiveDataFrameColumn<double>("Rate", rateSeries);
        var tr = ComputeRevenueTrendStats(rateSeries);
        return $"Bucket Mean {col.Mean():0.#}% | Med {col.Median():0.#}% | Min–Max {Convert.ToDouble(col.Min() ?? 0):0.#}%–{Convert.ToDouble(col.Max() ?? 0):0.#}%  •  Trend: {tr.TrendDirection}";
    }

    public static string BuildRateDistributionInsights(string label, IReadOnlyList<double> values, string suffix = "%")
    {
        if (values.Count == 0) return $"No {label.ToLowerInvariant()} data available.";
        var col = new PrimitiveDataFrameColumn<double>("Val", values);
        double mean = col.Mean();
        double med = col.Median();
        double sd = ComputeStdDev(col, mean);
        double min = Convert.ToDouble(col.Min() ?? 0.0);
        double max = Convert.ToDouble(col.Max() ?? 0.0);
        return $"{label} Mean {mean:0.#}{suffix} | Med {med:0.#}{suffix} | SD {sd:0.#}{suffix} | Range {min:0.#}{suffix}–{max:0.#}{suffix}";
    }

    public static string BuildSpendInsights(IReadOnlyList<double> spends)
    {
        if (spends.Count == 0) return "No customer spend data available.";
        var col = new PrimitiveDataFrameColumn<double>("Spend", spends);
        double mean = col.Mean();
        double med = col.Median();
        double sd = ComputeStdDev(col, mean);
        double max = Convert.ToDouble(col.Max() ?? 0.0);
        double sum = spends.Sum();
        double topShare = sum > 0 ? Math.Round(max / sum * 100.0, 1) : 0;
        return $"Spend Mean ₱{mean:N0} | Med ₱{med:N0} | SD ₱{sd:N0} | Max ₱{max:N0}  •  Top Customer Share: {topShare:0.#}%";
    }

    public static string BuildRatingInsights(IReadOnlyList<double> ratings)
    {
        if (ratings.Count == 0) return "No feedback ratings available.";
        var col = new PrimitiveDataFrameColumn<double>("Rating", ratings);
        double mean = col.Mean();
        double med = col.Median();
        double sd = ComputeStdDev(col, mean);
        int lowCnt = ratings.Count(r => r <= 2.0);
        double lowPct = Math.Round((double)lowCnt / ratings.Count * 100.0, 1);
        return $"Rating Mean {mean:0.00}★ | Med {med:0.#}★ | SD {sd:0.00}  •  Low Ratings (1–2★): {lowCnt} ({lowPct:0.#}%)";
    }
}
