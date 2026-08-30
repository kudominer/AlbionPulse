using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace AlbionDataAvalonia.Loot.Models;

public enum LootSourceKind
{
    Unknown,
    Mob,
    Player,
    Chest
}

public sealed record LootRecord(
    Guid Id,
    DateTime PickedUpAtUtc,
    string PlayerName,
    string PlayerAllianceName,
    string PlayerGuildName,
    bool? WasPartyMemberAtPickup,
    LootSourceKind SourceKind,
    string SourceName,
    string SourceAllianceName,
    string SourceGuildName,
    int? ServerId,
    string LocationName,
    string LocationId,
    long? ItemObjectId,
    int ItemId,
    string ItemUniqueName,
    string ItemName,
    int? Quality,
    long Amount,
    long? EstimatedMarketValue,
    long? TotalEstimatedMarketValue);

public sealed record LootTrackerSnapshot(
    bool IsDisabled,
    bool IsPaused,
    bool HasLocalPlayer,
    IReadOnlyList<LootRecord> Records);

[Index(nameof(PickedUpAtUtc))]
[Index(nameof(PlayerName))]
public sealed class LootItem
{
    public Guid Id { get; set; }
    public DateTime PickedUpAtUtc { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string PlayerAllianceName { get; set; } = string.Empty;
    public string PlayerGuildName { get; set; } = string.Empty;
    public bool? WasPartyMemberAtPickup { get; set; }
    public LootSourceKind SourceKind { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string SourceAllianceName { get; set; } = string.Empty;
    public string SourceGuildName { get; set; } = string.Empty;
    public int? ServerId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string LocationId { get; set; } = string.Empty;
    public long? ItemObjectId { get; set; }
    public int ItemId { get; set; }
    public string ItemUniqueName { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int? Quality { get; set; }
    public long Amount { get; set; }
    public long? EstimatedMarketValue { get; set; }
    public long? TotalEstimatedMarketValue { get; set; }

    public static LootItem FromRecord(LootRecord record) => new()
    {
        Id = record.Id,
        PickedUpAtUtc = record.PickedUpAtUtc,
        PlayerName = record.PlayerName,
        PlayerAllianceName = record.PlayerAllianceName,
        PlayerGuildName = record.PlayerGuildName,
        WasPartyMemberAtPickup = record.WasPartyMemberAtPickup,
        SourceKind = record.SourceKind,
        SourceName = record.SourceName,
        SourceAllianceName = record.SourceAllianceName,
        SourceGuildName = record.SourceGuildName,
        ServerId = record.ServerId,
        LocationName = record.LocationName,
        LocationId = record.LocationId,
        ItemObjectId = record.ItemObjectId,
        ItemId = record.ItemId,
        ItemUniqueName = record.ItemUniqueName,
        ItemName = record.ItemName,
        Quality = record.Quality,
        Amount = record.Amount,
        EstimatedMarketValue = record.EstimatedMarketValue,
        TotalEstimatedMarketValue = record.TotalEstimatedMarketValue
    };

    public LootRecord ToRecord() => new(
        Id,
        PickedUpAtUtc,
        PlayerName,
        PlayerAllianceName,
        PlayerGuildName,
        WasPartyMemberAtPickup,
        SourceKind,
        SourceName,
        SourceAllianceName,
        SourceGuildName,
        ServerId,
        LocationName,
        LocationId,
        ItemObjectId,
        ItemId,
        ItemUniqueName,
        ItemName,
        Quality,
        Amount,
        EstimatedMarketValue,
        TotalEstimatedMarketValue);
}
