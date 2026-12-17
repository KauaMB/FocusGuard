using FocusGuard.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace FocusGuard.Infrastructure.Notifications;

public sealed class LoggingAlertNotifier : IAlertNotifier
{
    private readonly ILogger<LoggingAlertNotifier> _logger;

    public LoggingAlertNotifier(ILogger<LoggingAlertNotifier> logger)
    {
        _logger = logger;
    }

    public void NotifyBlocked(string processName)
    {
        _logger.LogWarning(
            "[FOCUSGUARD] '{ProcessName}' foi bloqueado! Volta pro código.",
            processName);
    }
}