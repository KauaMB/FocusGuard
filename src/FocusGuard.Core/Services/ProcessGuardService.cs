using FocusGuard.Core.Interfaces;
using FocusGuard.Core.Models;
using Microsoft.Extensions.Logging;

namespace FocusGuard.Core.Services;

public sealed class ProcessGuardService
{
    private readonly IBlockedProcessProvider _blockedProcessProvider;
    private readonly IProcessTerminator _processTerminator;
    private readonly IAlertNotifier _alertNotifier;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ProcessGuardService> _logger;
    private readonly TimeSpan _alertCooldown;

    private readonly Lock _cooldownLock = new();
    private readonly Dictionary<string, DateTimeOffset> _lastAlertByProcess = new(StringComparer.OrdinalIgnoreCase);

    public ProcessGuardService(
        IBlockedProcessProvider blockedProcessProvider,
        IProcessTerminator processTerminator,
        IAlertNotifier alertNotifier,
        TimeProvider timeProvider,
        ILogger<ProcessGuardService> logger,
        TimeSpan? alertCooldown = null)
    {
        _blockedProcessProvider = blockedProcessProvider;
        _processTerminator = processTerminator;
        _alertNotifier = alertNotifier;
        _timeProvider = timeProvider;
        _logger = logger;
        _alertCooldown = alertCooldown ?? TimeSpan.FromSeconds(5);
    }

    public bool HandleProcessDetected(DetectedProcess process)
    {
        if (string.IsNullOrWhiteSpace(process.ProcessName))
        {
            return false;
        }

        var normalizedDetected = NormalizeProcessName(process.ProcessName);
        var isBlocked = _blockedProcessProvider
            .GetBlockedProcessNames()
            .Any(name => !string.IsNullOrWhiteSpace(name) &&
                         string.Equals(NormalizeProcessName(name), normalizedDetected, StringComparison.OrdinalIgnoreCase));

        if (!isBlocked)
        {
            return false;
        }

        _logger.LogWarning(
            "Processo bloqueado detectado: {ProcessName} (PID: {ProcessId}). Encerrando...",
            process.ProcessName,
            process.ProcessId);

        var terminated = _processTerminator.Terminate(process.ProcessId);

        if (!terminated)
        {
            _logger.LogWarning(
                "Não foi possível encerrar o processo {ProcessName} (PID: {ProcessId}). Ele pode já ter sido finalizado ou exigir privilégios extras.",
                process.ProcessName,
                process.ProcessId);
            return false;
        }

        if (ShouldNotify(normalizedDetected))
        {
            _alertNotifier.NotifyBlocked(process.ProcessName);
        }

        return true;
    }

    public static string NormalizeProcessName(string processName)
    {
        var trimmed = processName.Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? trimmed[..^4].ToLowerInvariant()
            : trimmed.ToLowerInvariant();
    }

    private bool ShouldNotify(string normalizedProcessName)
    {
        lock (_cooldownLock)
        {
            var now = _timeProvider.GetUtcNow();

            if (_lastAlertByProcess.TryGetValue(normalizedProcessName, out var lastAlert) &&
                (now - lastAlert) < _alertCooldown)
            {
                return false;
            }

            _lastAlertByProcess[normalizedProcessName] = now;
            return true;
        }
    }
}