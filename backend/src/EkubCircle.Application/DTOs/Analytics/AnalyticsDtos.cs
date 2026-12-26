namespace EkubCircle.Application.DTOs.Analytics;

public class AnalyticsOverviewDto
{
    public int TotalCircles { get; set; }
    public int ActiveCircles { get; set; }
    public int FormingCircles { get; set; }
    public int CompletedCircles { get; set; }
    public decimal TotalContributed { get; set; }
    public decimal TotalPayoutsDisbursed { get; set; }
    public decimal TotalReceivedByUser { get; set; }
    public double OnTimePaymentRate { get; set; }
    public int TotalPaymentsRecorded { get; set; }
    public int LatePaymentsCount { get; set; }
    public decimal WalletBalance { get; set; }
    public List<PaymentMethodBreakdownDto> PaymentMethods { get; set; } = new();
    public List<CircleProgressAnalyticsDto> CircleProgress { get; set; } = new();
    public List<MonthlyVolumeDto> MonthlyVolume { get; set; } = new();
}

public class PaymentMethodBreakdownDto
{
    public string Method { get; set; } = string.Empty;
    public int Count { get; set; }
    public decimal TotalAmount { get; set; }
    public double Percentage { get; set; }
}

public class CircleProgressAnalyticsDto
{
    public int CircleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int CompletedRounds { get; set; }
    public int TotalRounds { get; set; }
    public double CompletionPercent { get; set; }
    public decimal TotalPotValue { get; set; }
}

public class MonthlyVolumeDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Contributions { get; set; }
    public decimal Payouts { get; set; }
}
