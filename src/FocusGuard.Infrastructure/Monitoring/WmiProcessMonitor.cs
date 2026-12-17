using System.Management;
using FocusGuard.Core.Interfaces;
using FocusGuard.Core.Models;
using Microsoft.Extensions.Logging;

namespace FocusGuard.Infrastructure.Monitoring;

public sealed class WmiProcessMonitor : IProcessMonitor
{
    private const string ProcessStartQuery = "SELECT * FROM Win32_ProcessStartTrace";

    private readonly ILogger<WmiProcessMonitor> _logger;
    private readonly ManagementEventWatcher _watcher;
    private bool _isStarted;
    private bool _disposed;

    public event Action<DetectedProcess>? ProcessStarted;

    public WmiProcessMonitor(ILogger<WmiProcessMonitor> logger)
    {
        _logger = logger;
        var query = new WqlEventQuery(ProcessStartQuery);
        _watcher = new ManagementEventWatcher(query);
        _watcher.EventArrived += OnEventArrived;
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_isStarted)
        {
            return;
        }

        try
        {
            _watcher.Start();
            _isStarted = true;
            _logger.LogInformation("Monitor WMI iniciado. Escutando novos processos em tempo real...");
        }
        catch (ManagementException ex) when (ex.ErrorCode == ManagementStatus.AccessDenied)
        {
            _logger.LogCritical(
                ex,
                "Acesso negado ao iniciar o WMI (Win32_ProcessStartTrace). Execute o terminal ou Visual Studio como Administrador.");
            throw;
        }
    }

    public void Stop()
    {
        if (_disposed || !_isStarted)
        {
            return;
        }

        _watcher.Stop();
        _isStarted = false;
        _logger.LogInformation("Monitor WMI pausado.");
    }

    private void OnEventArrived(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var processName = e.NewEvent.Properties["ProcessName"].Value?.ToString();
            var rawPid = e.NewEvent.Properties["ProcessID"].Value;

            if (string.IsNullOrWhiteSpace(processName) || rawPid is null)
            {
                return;
            }

            var processId = Convert.ToInt32(rawPid);
            ProcessStarted?.Invoke(new DetectedProcess(processId, processName));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar evento WMI de criação de processo.");
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _watcher.EventArrived -= OnEventArrived;

        if (_isStarted)
        {
            _watcher.Stop();
            _isStarted = false;
        }

        _watcher.Dispose();
        _disposed = true;
    }
}