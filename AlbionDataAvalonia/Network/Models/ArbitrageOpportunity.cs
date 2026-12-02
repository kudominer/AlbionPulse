using System;

namespace AlbionDataAvalonia.Network.Models;

/// <summary>
/// A cross-market arbitrage opportunity: buy the same item cheaply at one market
/// (Buy location, cheapest offer) and sell it at a higher price at another market
/// (Sell location, highest request), after accounting for the sell market fee/tax.
///
/// This is purely derived from passively-captured market order data (sniffer).
/// No uploads, no writes to any server.
/// </summary>
public class ArbitrageOpportunity
{
    /// <summary>Unique name of the item (same as MarketOrder.ItemTypeId).</summary>
    public string ItemId { get; set; } = string.Empty;

    /// <summary>Display name of the item.</summary>
    public string ItemName { get; set; } = string.Empty;

    public byte QualityLevel { get; set; }

    public byte EnchantmentLevel { get; set; }

    /// <summary>Amount available at the sell-market request (or buy-market offer if only one side is present).</summary>
    public uint Amount { get; set; }

    /// <summary>Market location id where we buy (cheapest offer).</summary>
    public string BuyLocationId { get; set; } = string.Empty;

    public string BuyLocationName { get; set; } = string.Empty;

    /// <summary>Market location id where we sell (highest request).</summary>
    public string SellLocationId { get; set; } = string.Empty;

    public string SellLocationName { get; set; } = string.Empty;

    /// <summary>Unit price we pay at the buy market (silver).</summary>
    public ulong BuyUnitSilver { get; set; }

    /// <summary>Unit price we receive at the sell market (silver).</summary>
    public ulong SellUnitSilver { get; set; }

    /// <summary>Net profit in silver per unit, after sell market fee/tax.</summary>
    public long NetProfitSilver { get; set; }

    /// <summary>Return on investment in percent, relative to the buy price.</summary>
    public double RoiPercent { get; set; }

    /// <summary>Most recent capture timestamp (UTC) among the matched orders.</summary>
    public DateTime LastUpdatedUtc { get; set; }

    /// <summary>Compact human-readable freshness label (e.g. "&lt;1p", "5p").</summary>
    public string FreshnessText { get; set; } = string.Empty;

    /// <summary>True when both buy-market offer and sell-market request are available.</summary>
    public bool HasBothSides => BuyUnitSilver > 0 && SellUnitSilver > 0;

    /// <summary>True when both sides are present and net profit is strictly positive.</summary>
    public bool IsProfitable => HasBothSides && NetProfitSilver > 0;
}
