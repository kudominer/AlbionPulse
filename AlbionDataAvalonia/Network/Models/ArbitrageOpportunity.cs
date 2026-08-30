namespace AlbionDataAvalonia.Network.Models;

/// <summary>
/// A cross-market arbitrage opportunity: buy the same item cheaply at one market
/// (Buy location) and sell it at a higher price at another market (Sell location),
/// after accounting for the sell market fee/tax.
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

    /// <summary>Amount available at the buy (request) order.</summary>
    public uint Amount { get; set; }

    /// <summary>Market location id where we buy (the request / buy market).</summary>
    public string BuyLocationId { get; set; } = string.Empty;

    public string BuyLocationName { get; set; } = string.Empty;

    /// <summary>Market location id where we sell (the offer / sell market).</summary>
    public string SellLocationId { get; set; } = string.Empty;

    public string SellLocationName { get; set; } = string.Empty;

    /// <summary>Unit price we pay at the buy market (silver).</summary>
    public ulong BuyUnitSilver { get; set; }

    /// <summary>Unit price we receive at the sell market (silver).</summary>
    public ulong SellUnitSilver { get; set; }

    /// <summary>Net profit in silver per unit, after sell market fee/tax.</summary>
    public long NetProfitSilver { get; set; }

    /// <summary>Return on investment in percent, relative to the sell price.</summary>
    public double RoiPercent { get; set; }
}
