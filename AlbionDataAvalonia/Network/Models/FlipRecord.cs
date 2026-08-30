using AlbionDataAvalonia.Locations.Models;
using System;

namespace AlbionDataAvalonia.Network.Models;

public class ClosedFlip
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ItemId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public byte QualityLevel { get; set; }
    public int ImageQuality => QualityLevel > 0 ? QualityLevel : 1;
    public int Amount { get; set; }

    public DateTime BuyDate { get; set; }
    public DateTime SellDate { get; set; }
    public AlbionLocation? BuyLocation { get; set; }
    public AlbionLocation? SellLocation { get; set; }

    public double BuyUnitSilver { get; set; }
    public double SellUnitSilver { get; set; }

    public double TotalBuySilver => Math.Round(BuyUnitSilver * Amount, 2);
    public double TotalSellSilver => Math.Round(SellUnitSilver * Amount, 2);

    public double TaxPercent { get; set; }
    public double TaxSilver => Math.Round(TotalSellSilver * TaxPercent, 2);

    public double NetProfitSilver => Math.Round(TotalSellSilver - TaxSilver - TotalBuySilver, 2);

    public double RoiPercent => TotalBuySilver > 0 
        ? Math.Round((NetProfitSilver / TotalBuySilver) * 100.0, 2) 
        : 0;

    public bool IsCrossCity => BuyLocation?.IdInt != SellLocation?.IdInt;

    public TimeSpan HoldDuration => SellDate >= BuyDate ? SellDate - BuyDate : TimeSpan.Zero;
    public string HoldDurationFormatted
    {
        get
        {
            if (HoldDuration.TotalDays >= 1)
                return $"{(int)HoldDuration.TotalDays}d {HoldDuration.Hours}h";
            if (HoldDuration.TotalHours >= 1)
                return $"{(int)HoldDuration.TotalHours}h {HoldDuration.Minutes}m";
            return $"{HoldDuration.Minutes}m {HoldDuration.Seconds}s";
        }
    }
}

public class OpenFlip
{
    public string ItemId { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public byte QualityLevel { get; set; }
    public int ImageQuality => QualityLevel > 0 ? QualityLevel : 1;
    public int AmountRemaining { get; set; }
    public DateTime FirstBuyDate { get; set; }
    public DateTime LastBuyDate { get; set; }
    public double AverageBuyUnitSilver { get; set; }
    public double TotalInvestedSilver => Math.Round(AverageBuyUnitSilver * AmountRemaining, 2);
    public string LocationSummary { get; set; } = string.Empty;
}

public class FlipSummary
{
    public int TotalClosedFlips { get; set; }
    public double TotalNetProfitSilver { get; set; }
    public double AverageRoiPercent { get; set; }
    public double WinRatePercent { get; set; }
    public double TotalInvestedOpenSilver { get; set; }
    public double TotalGrossRevenueSilver { get; set; }
}
