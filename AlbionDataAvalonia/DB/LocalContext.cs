using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AlbionDataAvalonia.Auth.Models;
using AlbionDataAvalonia.Combat.Models;
using AlbionDataAvalonia.Gathering.Models;
using AlbionDataAvalonia.Legendary.Models;
using AlbionDataAvalonia.Loot.Models;
using AlbionDataAvalonia.Network.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AlbionDataAvalonia.DB
{
    public class LocalContext : DbContext
    {
        public DbSet<AlbionMail> AlbionMails { get; set; }
        public DbSet<Trade> Trades { get; set; }
        public DbSet<UserAuth> UserAuth { get; set; }
        public DbSet<GatheringCompletedSession> GatheringCompletedSessions { get; set; }
        public DbSet<GatheringCompletedSessionItem> GatheringCompletedSessionItems { get; set; }
        public DbSet<GatheringUnfinishedSessionCheckpoint> GatheringUnfinishedSessionCheckpoints { get; set; }
        public DbSet<LegendaryItem> LegendaryItems { get; set; }
        public DbSet<LegendaryItemTrait> LegendaryItemTraits { get; set; }
        public DbSet<CombatSession> CombatSessions { get; set; }
        public DbSet<CombatEncounter> CombatEncounters { get; set; }
        public DbSet<LootItem> LootItems { get; set; }

        public static readonly SemaphoreSlim DbWriteLock = new(1, 1);
        private static readonly object WalInitLock = new();
        private static bool _walInitialized;

        public static void EnsureWalMode()
        {
            if (_walInitialized) return;
            lock (WalInitLock)
            {
                if (_walInitialized) return;
                try
                {
                    Directory.CreateDirectory(AppData.DataDirectoryPath);
                    var connectionString = new SqliteConnectionStringBuilder
                    {
                        DataSource = AppData.DatabasePath,
                        DefaultTimeout = 5,
                        Pooling = false
                    }.ToString();

                    using var connection = new SqliteConnection(connectionString);
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "PRAGMA journal_mode = WAL;";
                    command.ExecuteNonQuery();
                    _walInitialized = true;
                }
                catch
                {
                    // Chấp nhận bỏ qua nếu DB chưa được khởi tạo, sẽ thử lại ở lần kế tiếp
                }
            }
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            Directory.CreateDirectory(AppData.DataDirectoryPath);

            EnsureWalMode();

            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = AppData.DatabasePath,
                DefaultTimeout = 5,
                Pooling = true
            }.ToString();

            optionsBuilder.UseSqlite(connectionString);
        }

        public static async Task ExecuteWriteAsync(Func<LocalContext, Task> action, CancellationToken cancellationToken = default)
        {
            await DbWriteLock.WaitAsync(cancellationToken);
            try
            {
                await using var db = new LocalContext();
                await action(db);
            }
            finally
            {
                DbWriteLock.Release();
            }
        }

        public static async Task<T> ExecuteWriteAsync<T>(Func<LocalContext, Task<T>> action, CancellationToken cancellationToken = default)
        {
            await DbWriteLock.WaitAsync(cancellationToken);
            try
            {
                await using var db = new LocalContext();
                return await action(db);
            }
            finally
            {
                DbWriteLock.Release();
            }
        }

    }
}
