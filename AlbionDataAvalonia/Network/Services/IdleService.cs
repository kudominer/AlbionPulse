using AlbionDataAvalonia.Settings;
using AlbionDataAvalonia.State;
using Serilog;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AlbionDataAvalonia.Network.Services
{
    public class IdleService
    {
        private readonly SettingsManager _settingsManager;
        private readonly PlayerState _playerState;

        private DateTime lastIdleCheckUtc = DateTime.UtcNow;
        private DateTime lastIdleResetUtc = DateTime.UtcNow;
        public event Action OnDetectedIdle = delegate { };

        public IdleService(SettingsManager settingsManager, PlayerState playerState)
        {
            _settingsManager = settingsManager;
            _playerState = playerState;
        }

        public Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            return Task.Run(async () =>
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    var checkMinutes = Math.Max(1, _settingsManager.AppSettings.NetworkDevicesIdleCheckMinutes);
                    var idleMinutes = Math.Max(1, _settingsManager.AppSettings.NetworkDevicesIdleMinutes);

                    try
                    {
                        await Task.Delay(TimeSpan.FromMinutes(checkMinutes), cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    var nowUtc = DateTime.UtcNow;
                    Log.Debug("Idle check running, last packet time: {LastPacketTime}, last idle check: {LastIdleCheck}", _playerState.LastPacketTime, lastIdleCheckUtc);
                    lastIdleCheckUtc = nowUtc;

                    // When no game packets have arrived yet (LastPacketTime == MinValue), measure
                    // idle elapsed time from lastIdleResetUtc so we don't tear down & reopen all
                    // Npcap adapters on every single 5-minute check tick.
                    var referenceTimeUtc = _playerState.LastPacketTime > lastIdleResetUtc
                        ? _playerState.LastPacketTime
                        : lastIdleResetUtc;

                    if ((nowUtc - referenceTimeUtc) > TimeSpan.FromMinutes(idleMinutes))
                    {
                        lastIdleResetUtc = nowUtc;
                        Log.Debug("Idle check triggered, last packet time: {LastPacketTime}", _playerState.LastPacketTime);
                        OnDetectedIdle?.Invoke();
                    }
                }
            }, cancellationToken);
        }
    }
}
