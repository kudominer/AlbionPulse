using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlbionDataAvalonia.Migrations
{
    /// <inheritdoc />
    public partial class AddCombatAndLootPersistence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CombatSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastActivityAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ElapsedSeconds = table.Column<long>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsPaused = table.Column<bool>(type: "INTEGER", nullable: false),
                    ServerId = table.Column<int>(type: "INTEGER", nullable: true),
                    PlayerName = table.Column<string>(type: "TEXT", nullable: false),
                    LocationName = table.Column<string>(type: "TEXT", nullable: false),
                    TotalDamageDealt = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalDamageReceived = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalHealingDone = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalHealingReceived = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalFameGained = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalSilverGained = table.Column<long>(type: "INTEGER", nullable: false),
                    CheckpointPayloadJson = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LootItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PickedUpAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PlayerName = table.Column<string>(type: "TEXT", nullable: false),
                    PlayerAllianceName = table.Column<string>(type: "TEXT", nullable: false),
                    PlayerGuildName = table.Column<string>(type: "TEXT", nullable: false),
                    WasPartyMemberAtPickup = table.Column<bool>(type: "INTEGER", nullable: true),
                    SourceKind = table.Column<int>(type: "INTEGER", nullable: false),
                    SourceName = table.Column<string>(type: "TEXT", nullable: false),
                    SourceAllianceName = table.Column<string>(type: "TEXT", nullable: false),
                    SourceGuildName = table.Column<string>(type: "TEXT", nullable: false),
                    ServerId = table.Column<int>(type: "INTEGER", nullable: true),
                    LocationName = table.Column<string>(type: "TEXT", nullable: false),
                    LocationId = table.Column<string>(type: "TEXT", nullable: false),
                    ItemObjectId = table.Column<long>(type: "INTEGER", nullable: true),
                    ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    ItemUniqueName = table.Column<string>(type: "TEXT", nullable: false),
                    ItemName = table.Column<string>(type: "TEXT", nullable: false),
                    Quality = table.Column<int>(type: "INTEGER", nullable: true),
                    Amount = table.Column<long>(type: "INTEGER", nullable: false),
                    EstimatedMarketValue = table.Column<long>(type: "INTEGER", nullable: true),
                    TotalEstimatedMarketValue = table.Column<long>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LootItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CombatEncounters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SessionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EncounterKey = table.Column<string>(type: "TEXT", nullable: false),
                    EncounterNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    LocationName = table.Column<string>(type: "TEXT", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ElapsedSeconds = table.Column<long>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    TotalDamageDealt = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalDamageReceived = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalHealingDone = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalHealingReceived = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalFameGained = table.Column<long>(type: "INTEGER", nullable: false),
                    TotalSilverGained = table.Column<long>(type: "INTEGER", nullable: false),
                    PlayersJson = table.Column<string>(type: "TEXT", nullable: false),
                    TimeBucketsJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatEncounters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CombatEncounters_CombatSessions_SessionId",
                        column: x => x.SessionId,
                        principalTable: "CombatSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CombatEncounters_SessionId",
                table: "CombatEncounters",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_CombatEncounters_StartedAtUtc",
                table: "CombatEncounters",
                column: "StartedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CombatSessions_IsActive",
                table: "CombatSessions",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_CombatSessions_LastActivityAtUtc",
                table: "CombatSessions",
                column: "LastActivityAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CombatSessions_StartedAtUtc",
                table: "CombatSessions",
                column: "StartedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LootItems_PickedUpAtUtc",
                table: "LootItems",
                column: "PickedUpAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LootItems_PlayerName",
                table: "LootItems",
                column: "PlayerName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CombatEncounters");

            migrationBuilder.DropTable(
                name: "LootItems");

            migrationBuilder.DropTable(
                name: "CombatSessions");
        }
    }
}
