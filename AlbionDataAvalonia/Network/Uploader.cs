using AlbionDataAvalonia.Network.Events;
using AlbionDataAvalonia.Network.Models;
using AlbionDataAvalonia.Network.Pow;
using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.State;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.Network.Services;

public class Uploader : IDisposable
{
    private readonly ConcurrentQueue<Upload> uploadQueue = new();
    private readonly ConcurrentBag<Task> runningTasks = new();
    private readonly SemaphoreSlim queueSignal = new(0);

    private PlayerState _playerState;
    private ConnectionService _connectionService;
    private SettingsManager _settingsManager;
    private AFMUploader _afmUploader;

    public event EventHandler<MarketUploadEventArgs> OnMarketUpload;
    public event EventHandler<GoldPriceUploadEventArgs> OnGoldPriceUpload;
    public event EventHandler<MarketHistoriesUploadEventArgs> OnMarketHistoryUpload;
    public event EventHandler<BanditEventUploadEventArgs> OnBanditEventUpload;

    public event Action? OnChange;

    public int uploadQueueCount => uploadQueue.Count;
    public int runningTasksCount => runningTasks.Count;

    public Uploader(PlayerState playerState, ConnectionService connectionService, SettingsManager settingsManager, AFMUploader aFMUploader)
    {
        _playerState = playerState;
        _connectionService = connectionService;
        _settingsManager = settingsManager;
        _afmUploader = aFMUploader;

        OnGoldPriceUpload += _playerState.GoldPriceUploadHandler;
        OnMarketUpload += _playerState.MarketUploadHandler;
        OnMarketHistoryUpload += _playerState.MarketHistoryUploadHandler;
        OnBanditEventUpload += _playerState.BanditEventUploadHandler;
    }

    // MARK: Upload MarketUpload
    private async Task Upload(MarketUpload marketUpload)
    {
        if (_playerState.AlbionServer == null)
        {
            return;
        }
        try
        {
            if (_playerState.UploadToAfmOnly)
            {
                var afmUploadStatus = await _afmUploader.UploadMarketOrder(marketUpload);
                OnMarketUpload?.Invoke(this, new MarketUploadEventArgs(marketUpload, _playerState.AlbionServer, afmUploadStatus, UploadScope.Private));
            }
            else
            {
                OnMarketUpload?.Invoke(this, new MarketUploadEventArgs(marketUpload, _playerState.AlbionServer, UploadStatus.Failed, UploadScope.Public));
            }
            Log.Debug("Market upload disabled by compliance policy. Identifier: {Identifier}", marketUpload.Identifier);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Exception in disabled market upload. Identifier: {Identifier}", marketUpload.Identifier);
        }
    }

    // MARK: Upload GoldPriceUpload
    private Task Upload(GoldPriceUpload goldHistoryUpload)
    {
        if (_playerState.AlbionServer != null)
        {
            OnGoldPriceUpload?.Invoke(this, new GoldPriceUploadEventArgs(goldHistoryUpload, _playerState.AlbionServer, UploadStatus.Failed, UploadScope.Public));
        }
        Log.Debug("Gold price upload disabled by compliance policy. Identifier: {Identifier}", goldHistoryUpload.Identifier);
        return Task.CompletedTask;
    }

    // MARK: Upload BanditEventUpload
    private Task Upload(BanditEventUpload banditEventUpload)
    {
        if (_playerState.AlbionServer != null)
        {
            OnBanditEventUpload?.Invoke(this, new BanditEventUploadEventArgs(banditEventUpload, _playerState.AlbionServer, UploadStatus.Failed, UploadScope.Public));
        }
        Log.Debug("Bandit event upload disabled by compliance policy. Identifier: {Identifier}", banditEventUpload.Identifier);
        return Task.CompletedTask;
    }

    // MARK: Upload MarketHistoriesUpload
    private Task Upload(MarketHistoriesUpload marketHistoriesUpload)
    {
        if (_playerState.AlbionServer != null)
        {
            OnMarketHistoryUpload?.Invoke(this, new MarketHistoriesUploadEventArgs(marketHistoriesUpload, _playerState.AlbionServer, UploadStatus.Failed, UploadScope.Public));
        }
        Log.Debug("Market history upload disabled by compliance policy. Identifier: {Identifier}", marketHistoriesUpload.Identifier);
        return Task.CompletedTask;
    }
    private byte[] SerializeData(object upload)
    {
        return JsonSerializer.SerializeToUtf8Bytes(upload, new JsonSerializerOptions { IncludeFields = true });
    }

    public void EnqueueUpload(Upload upload)
    {
        uploadQueue.Enqueue(upload);
        queueSignal.Release();
        OnChange?.Invoke();
    }

    private void RemoveCompletedTask(Task task)
    {
        runningTasks.TryTake(out task);
        OnChange?.Invoke();
    }

    public async Task ProcessItemsAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await queueSignal.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            while (runningTasks.Count < _settingsManager.UserSettings.DesiredThreadCount && uploadQueue.TryDequeue(out var upload))
            {
                OnChange?.Invoke();
                if (upload.MarketUpload is not null)
                {
                    var uploadTask = Upload(upload.MarketUpload);
                    runningTasks.Add(uploadTask);
                    OnChange?.Invoke();
                    _ = uploadTask.ContinueWith(t => RemoveCompletedTask(t), TaskScheduler.Default);
                }
                if (upload.GoldPriceUpload is not null)
                {
                    var uploadTask = Upload(upload.GoldPriceUpload);
                    runningTasks.Add(uploadTask);
                    OnChange?.Invoke();
                    _ = uploadTask.ContinueWith(t => RemoveCompletedTask(t), TaskScheduler.Default);
                }
                if (upload.MarketHistoriesUpload is not null)
                {
                    var uploadTask = Upload(upload.MarketHistoriesUpload);
                    runningTasks.Add(uploadTask);
                    OnChange?.Invoke();
                    _ = uploadTask.ContinueWith(t => RemoveCompletedTask(t), TaskScheduler.Default);
                }
                if (upload.BanditEventUpload is not null)
                {
                    var uploadTask = Upload(upload.BanditEventUpload);
                    runningTasks.Add(uploadTask);
                    OnChange?.Invoke();
                    _ = uploadTask.ContinueWith(t => RemoveCompletedTask(t), TaskScheduler.Default);
                }
            }
        }
    }

    private Task<UploadStatus> UploadData(byte[] data, AlbionServer server, string topic, Guid identifier)
    {
        Log.Debug("Public upload disabled by compliance policy. Topic: {Topic}, Identifier: {Identifier}", topic, identifier);
        return Task.FromResult(UploadStatus.Failed);
    }

    private Task<bool> UploadWithPow(PowRequest pow, string solution, byte[] data, string topic, AlbionServer server, HttpClient client, Guid identifier)
    {
        Log.Debug("PoW upload disabled by compliance policy. Topic: {Topic}, Identifier: {Identifier}", topic, identifier);
        return Task.FromResult(false);
    }

    public void Dispose()
    {
        OnGoldPriceUpload -= _playerState.GoldPriceUploadHandler;
        OnMarketUpload -= _playerState.MarketUploadHandler;
        OnMarketHistoryUpload -= _playerState.MarketHistoryUploadHandler;
        OnBanditEventUpload -= _playerState.BanditEventUploadHandler;
        Log.Information("Uploader disposed.");
    }
}
