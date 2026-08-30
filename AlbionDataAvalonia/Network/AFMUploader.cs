using AlbionDataAvalonia.Auth.Models;
using AlbionDataAvalonia.Auth.Services;
using AlbionDataAvalonia.Network.Events;
using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.State;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.Network.Services
{
    public class AFMUploader : IDisposable
    {
        private const string FlipperOrdersPath = "flipperOrders";
        private const string PrivateOrderSharesPath = "privateOrderShares";
        private const string PlayerCountPath = "playercount";
        private const string AchievementsPath = "be/achievements";
        private const string GlobalMultiplierPath = "be/globalMultiplier";
        private const string FestivitiesPath = "be/festivities";
        private const string ItemEstimatedMarketValuesPath = "itemEstimatedMarketValues";
        private const int MaxItemEstimatedMarketValueUploadBatchSize = 500;
        private const int MaxUploadedItemEstimatedMarketValueFingerprints = 5_000;
        private static readonly TimeSpan ItemEstimatedMarketValueBatchDelay = TimeSpan.FromSeconds(5);
        private static readonly JsonSerializerOptions AchievementUploadFingerprintSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        private static readonly JsonSerializerOptions AfmApiSerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly PlayerState _playerState;
        private readonly SettingsManager _settingsManager;
        private readonly AuthService _authService;

        private readonly HttpClient httpClient = new HttpClient();
        private readonly ConcurrentDictionary<ItemEstimatedMarketValueUploadKey, ItemEstimatedMarketValueUploadEntry> pendingItemEstimatedMarketValues = new();
        private readonly BoundedUploadFingerprintCache<ItemEstimatedMarketValueUploadFingerprint> uploadedItemEstimatedMarketValues = new(MaxUploadedItemEstimatedMarketValueFingerprints);

        private readonly object _headersLock = new();
        private readonly object globalMultiplierUploadFingerprintLock = new();
        private readonly object festivitiesUploadStateLock = new();
        private readonly object achievementUploadFingerprintLock = new();
        private readonly object itemEstimatedMarketValueUploadTimerLock = new();
        private GlobalMultiplierUploadFingerprint? lastUploadedGlobalMultiplier;
        private readonly Dictionary<int, FestivitiesUploadState> festivitiesUploadStates = [];
        private AchievementUploadFingerprint? lastUploadedAchievementUpload;
        private Timer? itemEstimatedMarketValueUploadTimer;
        private bool itemEstimatedMarketValueUploadScheduled;
        private int itemEstimatedMarketValueUploadInProgress;
        private bool disposed;
        public event EventHandler<AchievementsUploadEventArgs>? OnAchievementsUpload;
        public event EventHandler<GlobalMultiplierUploadEventArgs>? OnGlobalMultiplierUpload;
        public event EventHandler<FestivitiesUploadEventArgs>? OnFestivitiesUpload;
        public event EventHandler<ItemEstimatedMarketValueUploadEventArgs>? OnItemEstimatedMarketValueUpload;

        public AFMUploader(PlayerState playerState, SettingsManager settingsManager, AuthService authService)
        {
            _playerState = playerState;
            _settingsManager = settingsManager;
            _authService = authService;

            OnAchievementsUpload += _playerState.AchievementsUploadHandler;
            OnGlobalMultiplierUpload += _playerState.GlobalMultiplierUploadHandler;
            OnFestivitiesUpload += _playerState.FestivitiesUploadHandler;
            OnItemEstimatedMarketValueUpload += _playerState.ItemEstimatedMarketValueUploadHandler;
            _authService.FirebaseUserChanged += (user) => UpdateAuthHeader(user);
        }

        private void UpdateAuthHeader(FirebaseAuthResponse? user)
        {
            lock (_headersLock)
            {
                try
                {
                    if (user is not null &&
                        !string.IsNullOrWhiteSpace(user.IdToken) &&
                        !string.IsNullOrWhiteSpace(user.LocalId))
                    {
                        var newAuth = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", user.IdToken);

                        // Only set if changed to reduce churn
                        if (!Equals(httpClient.DefaultRequestHeaders.Authorization, newAuth))
                        {
                            httpClient.DefaultRequestHeaders.Authorization = newAuth;
                        }

                        // Replace X-User-Id safely, avoiding validation exceptions
                        httpClient.DefaultRequestHeaders.Remove("X-User-Id");
                        if (!httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-User-Id", user.LocalId))
                        {
                            Log.Warning("Failed to set X-User-Id header due to validation.");
                        }

                        Log.Debug("Set AFM upload auth header for user");
                    }
                    else
                    {
                        httpClient.DefaultRequestHeaders.Authorization = null;
                        httpClient.DefaultRequestHeaders.Remove("X-User-Id");
                        Log.Debug("Cleared AFM upload auth header, since no user is logged in");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error while updating AFM upload auth header; clearing headers as a fallback.");
                    httpClient.DefaultRequestHeaders.Authorization = null;
                    httpClient.DefaultRequestHeaders.Remove("X-User-Id");
                }
            }
        }

        public void Initialize()
        {
            httpClient.BaseAddress = new Uri(_settingsManager.AppSettings.AfmDataClientIngestApiBase);
            httpClient.DefaultRequestHeaders.UserAgent.Clear();
            var version = AlbionDataAvalonia.ClientUpdater.GetVersion() ?? "unknown";
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd($"afmDataClient-v.{version}");
            httpClient.DefaultRequestHeaders.Referrer = new Uri("https://github.com/JPCodeCraft/AlbionDataAvalonia");

            // Ensure we apply headers immediately if a session already exists.
            UpdateAuthHeader(_authService.CurrentFirebaseUser);
        }

        public Task<UploadStatus> UploadMarketOrder(MarketUpload marketUpload)
        {
            Log.Debug("AFM market order upload disabled by compliance policy. Identifier: {Identifier}", marketUpload.Identifier);
            return Task.FromResult(UploadStatus.Failed);
        }

        public async Task<PrivateOrderSharesResponse?> GetPrivateOrderSharesAsync(CancellationToken cancellationToken = default)
        {
            var requestUri = httpClient.BaseAddress is null
                ? null
                : new Uri(httpClient.BaseAddress, PrivateOrderSharesPath);

            try
            {
                if (!await EnsureReadyForPrivateOrderSharesAsync(requestUri, cancellationToken))
                {
                    return null;
                }

                async Task<HttpResponseMessage> SendAsync()
                {
                    return await httpClient.GetAsync(requestUri, cancellationToken);
                }

                using var response = await SendWithUnauthorizedRecoveryAsync(SendAsync, cancellationToken);
                if (response is null)
                {
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    await LogPrivateOrderSharesFailure("load", requestUri!, response);
                    return null;
                }

                return await response.Content.ReadFromJsonAsync<PrivateOrderSharesResponse>(AfmApiSerializerOptions, cancellationToken);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Exception while loading private order shares. RequestUri: {RequestUri}", requestUri);
                return null;
            }
        }

        public Task<SavePrivateOrderSharesResponse?> SavePrivateOrderSharesAsync(IEnumerable<string> sharedUsers, CancellationToken cancellationToken = default)
        {
            Log.Debug("Saving private order shares disabled by compliance policy.");
            return Task.FromResult<SavePrivateOrderSharesResponse?>(null);
        }

        private async Task<bool> EnsureReadyForPrivateOrderSharesAsync(Uri? requestUri, CancellationToken cancellationToken)
        {
            if (requestUri is null)
            {
                Log.Error("Cannot access private order shares because AFM base address is not initialized.");
                return false;
            }

            var hasValidToken = await _authService.EnsureValidTokenAsync(cancellationToken: cancellationToken);
            if (!hasValidToken)
            {
                Log.Error("Cannot access private order shares without a valid Firebase session.");
                return false;
            }

            if (_authService.FirebaseUserId is null)
            {
                Log.Error("Cannot access private order shares without a Firebase user ID.");
                return false;
            }

            return true;
        }

        private async Task<HttpResponseMessage?> SendWithUnauthorizedRecoveryAsync(
            Func<Task<HttpResponseMessage>> sendAsync,
            CancellationToken cancellationToken)
        {
            var response = await sendAsync();
            if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                return response;
            }

            response.Dispose();

            var recovered = await _authService.TryRecoverFromUnauthorizedAsync(cancellationToken);
            if (!recovered)
            {
                Log.Error("Private order shares request could not recover from unauthorized response.");
                return null;
            }

            return await sendAsync();
        }

        private static async Task LogPrivateOrderSharesFailure(string operation, Uri requestUri, HttpResponseMessage response)
        {
            var responseBody = await SafeReadResponseBodyAsync(response);
            Log.Error(
                "Failed to {Operation} private order shares. RequestUri: {RequestUri}. StatusCode: {StatusCode}. ResponseBody: {ResponseBody}",
                operation,
                requestUri,
                response.StatusCode,
                responseBody);
        }

        public void UploadPlayerCount(PlayerCount playerCount)
        {
            _ = Upload(playerCount);
        }

        public void UploadAchievements(AchievementUpload achievementUpload)
        {
            var fingerprint = CreateAchievementUploadFingerprint(achievementUpload);
            lock (achievementUploadFingerprintLock)
            {
                if (lastUploadedAchievementUpload.HasValue && lastUploadedAchievementUpload.Value.Equals(fingerprint))
                {
                    Log.Verbose("Skipping duplicate achievements upload. ServerId: {ServerId}. Character: {CharacterName}. AchievementsCount: {AchievementsCount}.", achievementUpload.ServerId, achievementUpload.CharacterName, achievementUpload.Achievements.Count);
                    return;
                }
            }

            _ = Upload(achievementUpload, fingerprint);
        }

        public void UploadGlobalMultiplier(GlobalMultiplierUpload globalMultiplierUpload)
        {
            var fingerprint = new GlobalMultiplierUploadFingerprint(globalMultiplierUpload.ServerId, globalMultiplierUpload.GlobalMultiplier);
            lock (globalMultiplierUploadFingerprintLock)
            {
                if (lastUploadedGlobalMultiplier.HasValue && lastUploadedGlobalMultiplier.Value.Equals(fingerprint))
                {
                    Log.Verbose("Skipping duplicate global multiplier upload. ServerId: {ServerId}. GlobalMultiplier: {GlobalMultiplier}.", globalMultiplierUpload.ServerId, globalMultiplierUpload.GlobalMultiplier);
                    return;
                }
            }

            _ = Upload(globalMultiplierUpload, fingerprint);
        }

        public void UploadFestivities(FestivitiesUpload festivitiesUpload)
        {
            var fingerprint = CreateFestivitiesUploadFingerprint(festivitiesUpload);
            lock (festivitiesUploadStateLock)
            {
                if (!festivitiesUploadStates.TryGetValue(festivitiesUpload.ServerId, out var state))
                {
                    state = new FestivitiesUploadState();
                    festivitiesUploadStates[festivitiesUpload.ServerId] = state;
                }

                var hadPendingUpload = state.DesiredRequest is not null;
                var request = new FestivitiesUploadRequest(
                    festivitiesUpload,
                    fingerprint,
                    ++state.RequestVersion);
                state.DesiredRequest = request;

                if (state.IsUploading)
                {
                    Log.Verbose(
                        "Coalescing festivities upload behind the in-flight request. ServerId: {ServerId}. EventsCount: {EventsCount}.",
                        festivitiesUpload.ServerId,
                        festivitiesUpload.Events.Count);
                    return;
                }

                if (!hadPendingUpload
                    && state.LastUploadedFingerprint.HasValue
                    && state.LastUploadedFingerprint.Value.Equals(fingerprint))
                {
                    state.DesiredRequest = null;
                    Log.Verbose(
                        "Skipping duplicate festivities upload. ServerId: {ServerId}. EventsCount: {EventsCount}.",
                        festivitiesUpload.ServerId,
                        festivitiesUpload.Events.Count);
                    return;
                }

                if (_authService.CurrentFirebaseUser is null)
                {
                    Log.Debug(
                        "Retaining festivities snapshot until another upload attempt because no Firebase session exists. ServerId: {ServerId}. EventsCount: {EventsCount}.",
                        festivitiesUpload.ServerId,
                        festivitiesUpload.Events.Count);
                    return;
                }

                state.IsUploading = true;
            }

            _ = ProcessFestivitiesUploadsAsync(festivitiesUpload.ServerId);
        }

        private async Task ProcessFestivitiesUploadsAsync(int serverId)
        {
            while (true)
            {
                FestivitiesUploadRequest request;
                lock (festivitiesUploadStateLock)
                {
                    var state = festivitiesUploadStates[serverId];
                    if (state.DesiredRequest is null)
                    {
                        state.IsUploading = false;
                        return;
                    }

                    request = state.DesiredRequest;
                }

                UploadStatus status;
                try
                {
                    status = await Upload(request.Upload);
                }
                catch (Exception ex)
                {
                    Log.Error(
                        ex,
                        "Unexpected error while processing festivities uploads for server {ServerId}.",
                        serverId);
                    status = UploadStatus.Failed;
                }

                lock (festivitiesUploadStateLock)
                {
                    var state = festivitiesUploadStates[serverId];
                    if (status == UploadStatus.Success)
                    {
                        state.LastUploadedFingerprint = request.Fingerprint;
                    }

                    var desiredRequest = state.DesiredRequest;
                    if (status == UploadStatus.Success
                        && desiredRequest is not null
                        && desiredRequest.Fingerprint.Equals(request.Fingerprint))
                    {
                        state.DesiredRequest = null;
                        state.IsUploading = false;
                        return;
                    }

                    if (status == UploadStatus.Failed
                        && (desiredRequest is null || desiredRequest.Version == request.Version))
                    {
                        state.IsUploading = false;
                        return;
                    }
                }
            }
        }

        public void QueueItemEstimatedMarketValue(string itemUniqueName, long emv, int quality, long? blackMarketEmv = null)
        {
            var serverId = _playerState.AlbionServer?.Id;
            if (serverId is null)
            {
                Log.Debug("Skipping item estimated market value upload because server is not set. ItemUniqueName: {ItemUniqueName}. Quality: {Quality}. Emv: {Emv}. BlackMarketEmv: {BlackMarketEmv}.", itemUniqueName, quality, emv, blackMarketEmv);
                return;
            }

            if (_authService.CurrentFirebaseUser is null)
            {
                Log.Debug("Skipping item estimated market value upload because no Firebase session exists. ServerId: {ServerId}. ItemUniqueName: {ItemUniqueName}. Quality: {Quality}. Emv: {Emv}. BlackMarketEmv: {BlackMarketEmv}.", serverId, itemUniqueName, quality, emv, blackMarketEmv);
                return;
            }

            if (!IsValidItemEstimatedMarketValue(itemUniqueName, emv, quality, blackMarketEmv))
            {
                Log.Debug("Skipping invalid item estimated market value. ServerId: {ServerId}. ItemUniqueName: {ItemUniqueName}. Quality: {Quality}. Emv: {Emv}. BlackMarketEmv: {BlackMarketEmv}.", serverId, itemUniqueName, quality, emv, blackMarketEmv);
                return;
            }

            var day = DateOnly.FromDateTime(DateTime.UtcNow);
            var fingerprint = new ItemEstimatedMarketValueUploadFingerprint(serverId.Value, itemUniqueName, quality, day, emv, blackMarketEmv);
            if (uploadedItemEstimatedMarketValues.Contains(fingerprint))
            {
                Log.Verbose("Skipping duplicate item estimated market value upload. ServerId: {ServerId}. ItemUniqueName: {ItemUniqueName}. Quality: {Quality}. Emv: {Emv}. BlackMarketEmv: {BlackMarketEmv}. Day: {Day}.", serverId.Value, itemUniqueName, quality, emv, blackMarketEmv, day);
                return;
            }

            var key = new ItemEstimatedMarketValueUploadKey(serverId.Value, itemUniqueName, quality, day);
            var entry = new ItemEstimatedMarketValueUploadEntry
            {
                ItemUniqueName = itemUniqueName,
                Emv = emv,
                BlackMarketEmv = blackMarketEmv,
                Quality = quality,
                Day = day
            };
            pendingItemEstimatedMarketValues.AddOrUpdate(
                key,
                entry,
                (_, existing) => new ItemEstimatedMarketValueUploadEntry
                {
                    ItemUniqueName = entry.ItemUniqueName,
                    Emv = entry.Emv,
                    BlackMarketEmv = entry.BlackMarketEmv ?? existing.BlackMarketEmv,
                    Quality = entry.Quality,
                    Day = entry.Day
                });

            ScheduleItemEstimatedMarketValueUpload();
        }

        private static bool IsValidItemEstimatedMarketValue(string itemUniqueName, long emv, int quality, long? blackMarketEmv)
        {
            return !string.IsNullOrWhiteSpace(itemUniqueName)
                && !string.Equals(itemUniqueName, "Unknown Item", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(itemUniqueName, "Unset", StringComparison.OrdinalIgnoreCase)
                && emv > 0
                && (blackMarketEmv is null or > 0)
                && quality >= 1
                && quality <= 5;
        }

        private void ScheduleItemEstimatedMarketValueUpload()
        {
            lock (itemEstimatedMarketValueUploadTimerLock)
            {
                if (disposed || itemEstimatedMarketValueUploadScheduled)
                {
                    return;
                }

                itemEstimatedMarketValueUploadScheduled = true;
                itemEstimatedMarketValueUploadTimer ??= new Timer(_ => _ = UploadPendingItemEstimatedMarketValues());
                itemEstimatedMarketValueUploadTimer.Change(ItemEstimatedMarketValueBatchDelay, Timeout.InfiniteTimeSpan);
            }
        }

        private async Task UploadPendingItemEstimatedMarketValues()
        {
            lock (itemEstimatedMarketValueUploadTimerLock)
            {
                itemEstimatedMarketValueUploadScheduled = false;
            }

            if (Interlocked.Exchange(ref itemEstimatedMarketValueUploadInProgress, 1) == 1)
            {
                ScheduleItemEstimatedMarketValueUpload();
                return;
            }

            try
            {
                var snapshot = pendingItemEstimatedMarketValues.ToArray();
                if (snapshot.Length == 0)
                {
                    return;
                }

                var items = new List<ItemEstimatedMarketValueUploadEntry>(snapshot.Length);
                int? serverId = null;

                foreach (var pair in snapshot)
                {
                    if (!pendingItemEstimatedMarketValues.TryRemove(pair.Key, out var entry))
                    {
                        continue;
                    }

                    serverId ??= pair.Key.ServerId;
                    if (serverId.Value != pair.Key.ServerId)
                    {
                        pendingItemEstimatedMarketValues[pair.Key] = entry;
                        continue;
                    }

                    items.Add(entry);
                }

                if (serverId is null || items.Count == 0)
                {
                    return;
                }

                foreach (var chunk in items.Chunk(MaxItemEstimatedMarketValueUploadBatchSize))
                {
                    foreach (var item in chunk)
                    {
                        Log.Debug("Uploading item estimated market value. ServerId: {ServerId}. ItemUniqueName: {ItemUniqueName}. Quality: {Quality}. Emv: {Emv}. BlackMarketEmv: {BlackMarketEmv}. Day: {Day}.", serverId.Value, item.ItemUniqueName, item.Quality, item.Emv, item.BlackMarketEmv, item.Day);
                    }

                    var upload = new ItemEstimatedMarketValueUpload
                    {
                        ServerId = serverId.Value,
                        Items = chunk.ToList()
                    };

                    await Upload(upload);
                }

                if (!pendingItemEstimatedMarketValues.IsEmpty)
                {
                    ScheduleItemEstimatedMarketValueUpload();
                }
            }
            finally
            {
                Interlocked.Exchange(ref itemEstimatedMarketValueUploadInProgress, 0);
            }
        }

        private Task<UploadStatus> Upload(ItemEstimatedMarketValueUpload itemEstimatedMarketValueUpload)
        {
            var identifier = itemEstimatedMarketValueUpload.Identifier;
            OnItemEstimatedMarketValueUpload?.Invoke(this, new ItemEstimatedMarketValueUploadEventArgs(itemEstimatedMarketValueUpload, UploadStatus.Failed, UploadScope.Private, identifier));
            Log.Debug("AFM item estimated market values upload disabled by compliance policy. Identifier: {Identifier}", identifier);
            return Task.FromResult(UploadStatus.Failed);
        }

        private Task Upload(PlayerCount playerCount)
        {
            Log.Debug("AFM player count upload disabled by compliance policy.");
            return Task.CompletedTask;
        }

        private Task<UploadStatus> Upload(AchievementUpload achievementUpload, AchievementUploadFingerprint fingerprint)
        {
            var identifier = Guid.NewGuid();
            OnAchievementsUpload?.Invoke(this, new AchievementsUploadEventArgs(achievementUpload, UploadStatus.Failed, UploadScope.Private, identifier));
            Log.Debug("AFM achievements upload disabled by compliance policy. Identifier: {Identifier}", identifier);
            return Task.FromResult(UploadStatus.Failed);
        }

        private Task<UploadStatus> Upload(GlobalMultiplierUpload globalMultiplierUpload, GlobalMultiplierUploadFingerprint fingerprint)
        {
            var identifier = Guid.NewGuid();
            OnGlobalMultiplierUpload?.Invoke(this, new GlobalMultiplierUploadEventArgs(globalMultiplierUpload, UploadStatus.Failed, UploadScope.Private, identifier));
            Log.Debug("AFM global multiplier upload disabled by compliance policy. Identifier: {Identifier}", identifier);
            return Task.FromResult(UploadStatus.Failed);
        }

        private Task<UploadStatus> Upload(FestivitiesUpload festivitiesUpload)
        {
            var identifier = Guid.NewGuid();
            OnFestivitiesUpload?.Invoke(
                this,
                new FestivitiesUploadEventArgs(
                    festivitiesUpload,
                    UploadStatus.Failed,
                    UploadScope.Private,
                    identifier));
            Log.Debug("AFM festivities upload disabled by compliance policy. Identifier: {Identifier}", identifier);
            return Task.FromResult(UploadStatus.Failed);
        }

        private static async Task<string> SafeReadResponseBodyAsync(HttpResponseMessage response)
        {
            try
            {
                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                return $"<failed to read response body: {ex.Message}>";
            }
        }

        private async Task LogHttpFailure(
            string uploadType,
            Uri requestUri,
            Guid identifier,
            HttpResponseMessage response,
            string message,
            string? marketUploadSummary = null,
            string? playerCountSummary = null,
            string? characterName = null,
            int? achievementsCount = null,
            int? serverId = null,
            double? globalMultiplier = null,
            string? itemEstimatedMarketValueSummary = null)
        {
            var responseBody = await SafeReadResponseBodyAsync(response);
            Log.Error(
                "{Message} UploadType: {UploadType}. RequestUri: {RequestUri}. Identifier: {Identifier}. StatusCode: {StatusCode}. ResponseBody: {ResponseBody}. ServerId: {ServerId}. CharacterName: {CharacterName}. AchievementsCount: {AchievementsCount}. GlobalMultiplier: {GlobalMultiplier}. MarketUploadSummary: {MarketUploadSummary}. PlayerCountSummary: {PlayerCountSummary}. ItemEstimatedMarketValueSummary: {ItemEstimatedMarketValueSummary}",
                message,
                uploadType,
                requestUri,
                identifier,
                response.StatusCode,
                responseBody,
                serverId,
                characterName,
                achievementsCount,
                globalMultiplier,
                marketUploadSummary,
                playerCountSummary,
                itemEstimatedMarketValueSummary);
        }

        private void LogAfmException(
            Exception ex,
            string uploadType,
            Uri? requestUri,
            Guid identifier,
            string? marketUploadSummary = null,
            string? playerCountSummary = null,
            string? characterName = null,
            int? achievementsCount = null,
            int? serverId = null,
            double? globalMultiplier = null,
            string? itemEstimatedMarketValueSummary = null)
        {
            Log.Error(
                ex,
                "Exception while uploading to AFM. UploadType: {UploadType}. RequestUri: {RequestUri}. Identifier: {Identifier}. ServerId: {ServerId}. CharacterName: {CharacterName}. AchievementsCount: {AchievementsCount}. GlobalMultiplier: {GlobalMultiplier}. MarketUploadSummary: {MarketUploadSummary}. PlayerCountSummary: {PlayerCountSummary}. ItemEstimatedMarketValueSummary: {ItemEstimatedMarketValueSummary}",
                uploadType,
                requestUri,
                identifier,
                serverId,
                characterName,
                achievementsCount,
                globalMultiplier,
                marketUploadSummary,
                playerCountSummary,
                itemEstimatedMarketValueSummary);
        }

        private static string GetMarketUploadSummary(MarketUpload marketUpload)
        {
            var offers = marketUpload.Orders.Count(x => x.AuctionType == AuctionType.offer);
            var requests = marketUpload.Orders.Count(x => x.AuctionType == AuctionType.request);
            var locations = string.Join(",", marketUpload.Orders.Select(x => x.Location.MarketLocation?.FriendlyName ?? "Unknown").Distinct());
            return $"Offers={offers}; Requests={requests}; Locations={locations}";
        }

        private static string GetPlayerCountSummary(PlayerCount playerCount)
        {
            return $"Server={playerCount.Server?.Name ?? "Unknown"}; ServerId={playerCount.Server?.Id}; Location={playerCount.Location?.FriendlyName ?? "Unknown"}; DateTime={playerCount.DateTime:O}; NonFlaggedCount={playerCount.NonFlaggedCount}; FlaggedCount={playerCount.FlaggedCount}; IsBz={playerCount.IsBz}";
        }

        private static string GetItemEstimatedMarketValueUploadSummary(ItemEstimatedMarketValueUpload upload)
        {
            return $"Items={upload.Items.Count}; BlackMarketItems={upload.Items.Count(x => x.BlackMarketEmv.HasValue)}; Day={upload.Items.FirstOrDefault()?.Day}; Qualities={string.Join(",", upload.Items.Select(x => x.Quality).Distinct())}";
        }

        private static FestivitiesUploadFingerprint CreateFestivitiesUploadFingerprint(
            FestivitiesUpload upload)
        {
            var normalizedEvents = upload.Events
                .Select(festivity => new FestivitiesUploadFingerprintEvent(
                    festivity.Kind,
                    festivity.Category,
                    festivity.UniqueName,
                    festivity.StartTime,
                    festivity.EndTime))
                .Distinct()
                .OrderBy(festivity => festivity.StartTime)
                .ThenBy(festivity => festivity.EndTime)
                .ThenBy(festivity => festivity.Category, StringComparer.Ordinal)
                .ThenBy(festivity => festivity.UniqueName, StringComparer.Ordinal)
                .ThenBy(festivity => festivity.Kind)
                .ToArray();

            var payload = new FestivitiesUploadFingerprintPayload(
                upload.ServerId,
                normalizedEvents);
            var json = JsonSerializer.Serialize(
                payload,
                AchievementUploadFingerprintSerializerOptions);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

            return new FestivitiesUploadFingerprint(upload.ServerId, hash);
        }

        private static AchievementUploadFingerprint CreateAchievementUploadFingerprint(AchievementUpload upload)
        {
            var normalizedAchievements = upload.Achievements
                .Select(x => new AchievementUploadFingerprintEntry(x.Id ?? string.Empty, x.Level))
                .OrderBy(x => x.Id, StringComparer.Ordinal)
                .ThenBy(x => x.Level)
                .ToArray();

            var characterName = upload.CharacterName ?? string.Empty;
            var payload = new AchievementUploadFingerprintPayload(upload.ServerId, characterName, normalizedAchievements);
            var json = JsonSerializer.Serialize(payload, AchievementUploadFingerprintSerializerOptions);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

            return new AchievementUploadFingerprint(upload.ServerId, characterName, hash);
        }

        public void Dispose()
        {
            disposed = true;
            itemEstimatedMarketValueUploadTimer?.Dispose();
            httpClient.Dispose();
        }

        private readonly record struct ItemEstimatedMarketValueUploadKey(
            int ServerId,
            string ItemUniqueName,
            int Quality,
            DateOnly Day);

        private readonly record struct GlobalMultiplierUploadFingerprint(
            int ServerId,
            double GlobalMultiplier);

        private readonly record struct FestivitiesUploadFingerprint(
            int ServerId,
            string PayloadHash);

        private readonly record struct FestivitiesUploadFingerprintPayload(
            int ServerId,
            FestivitiesUploadFingerprintEvent[] Events);

        private readonly record struct FestivitiesUploadFingerprintEvent(
            byte Kind,
            string Category,
            string UniqueName,
            DateTime StartTime,
            DateTime EndTime);

        private sealed record FestivitiesUploadRequest(
            FestivitiesUpload Upload,
            FestivitiesUploadFingerprint Fingerprint,
            long Version);

        private sealed class FestivitiesUploadState
        {
            public FestivitiesUploadRequest? DesiredRequest { get; set; }
            public FestivitiesUploadFingerprint? LastUploadedFingerprint { get; set; }
            public long RequestVersion { get; set; }
            public bool IsUploading { get; set; }
        }

        private readonly record struct AchievementUploadFingerprint(
            int ServerId,
            string CharacterName,
            string PayloadHash);

        private readonly record struct AchievementUploadFingerprintPayload(
            int ServerId,
            string CharacterName,
            AchievementUploadFingerprintEntry[] Achievements);

        private readonly record struct AchievementUploadFingerprintEntry(
            string Id,
            byte Level);

        private readonly record struct ItemEstimatedMarketValueUploadFingerprint(
            int ServerId,
            string ItemUniqueName,
            int Quality,
            DateOnly Day,
            long Emv,
            long? BlackMarketEmv);
    }
}
