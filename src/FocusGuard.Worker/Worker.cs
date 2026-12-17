using FocusGuard.Core.Interfaces;
using FocusGuard.Core.Models;
using FocusGuard.Core.Services;

namespace FocusGuard.Worker;

public sealed class Worker : BackgroundService
{
    private readonly IProcessMonitor _processMonitor;
    private readonly ProcessGuardService _guardService;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IProcessMonitor processMonitor,
        ProcessGuardService guardService,
        ILogger<Worker> logger)
    {
        _processMonitor = processMonitor;
        _guardService = guardService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processMonitor.ProcessStarted += OnProcessStarted;

        try
        {
            _processMonitor.Start();

            // Mantém o serviço vivo sem consumir CPU (zero loop/polling) até você apertar Ctrl+C
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("FocusGuard encerrando normalmente...");
        }
        finally
        {
            _processMonitor.ProcessStarted -= OnProcessStarted;
            _processMonitor.Stop();
        }
    }

    private void OnProcessStarted(DetectedProcess process)
    {
        _guardService.HandleProcessDetected(process);
    }
}