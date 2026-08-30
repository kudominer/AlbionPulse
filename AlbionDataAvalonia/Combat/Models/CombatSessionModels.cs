using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace AlbionDataAvalonia.Combat.Models;

[Index(nameof(StartedAtUtc))]
[Index(nameof(LastActivityAtUtc))]
[Index(nameof(IsActive))]
public sealed class CombatSession
{
    public Guid Id { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public DateTime LastActivityAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public long ElapsedSeconds { get; set; }
    public bool IsActive { get; set; }
    public bool IsPaused { get; set; }
    public int? ServerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string LocationName { get; set; } = string.Empty;
    public long TotalDamageDealt { get; set; }
    public long TotalDamageReceived { get; set; }
    public long TotalHealingDone { get; set; }
    public long TotalHealingReceived { get; set; }
    public long TotalFameGained { get; set; }
    public long TotalSilverGained { get; set; }
    public string? CheckpointPayloadJson { get; set; }
    public List<CombatEncounter> Encounters { get; set; } = new();
}

[Index(nameof(SessionId))]
[Index(nameof(StartedAtUtc))]
public sealed class CombatEncounter
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public CombatSession? Session { get; set; }
    public string EncounterKey { get; set; } = string.Empty;
    public int EncounterNumber { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? EndedAtUtc { get; set; }
    public long ElapsedSeconds { get; set; }
    public bool IsActive { get; set; }
    public long TotalDamageDealt { get; set; }
    public long TotalDamageReceived { get; set; }
    public long TotalHealingDone { get; set; }
    public long TotalHealingReceived { get; set; }
    public long TotalFameGained { get; set; }
    public long TotalSilverGained { get; set; }
    public string PlayersJson { get; set; } = string.Empty;
    public string TimeBucketsJson { get; set; } = string.Empty;
}

public sealed record CombatSessionCheckpointPayload(
    List<CombatTrackedEntityCheckpoint> Entities,
    List<CombatPauseIntervalSnapshot> PauseIntervals,
    long? AnchorGameTimeMilliseconds,
    DateTime? AnchorUtc,
    bool AnchorFromTimeSync,
    int NextEncounterNumber);

public sealed record CombatTrackedEntityCheckpoint(
    string EntityKey,
    long? ObjectId,
    Guid? Guid,
    string Name,
    CombatEntityRole Role,
    bool IsPartyMember,
    bool IsLocalPlayer,
    DateTime LastSeenAtUtc);
