using System.ComponentModel;
using System.Diagnostics;
using FocusGuard.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace FocusGuard.Infrastructure.Termination;

public sealed class WindowsProcessTerminator : IProcessTerminator
{
    private readonly ILogger<WindowsProcessTerminator> _logger;

    public WindowsProcessTerminator(ILogger<WindowsProcessTerminator> logger)
    {
        _logger = logger;
    }

    public bool Terminate(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);

            if (process.HasExited)
            {
                return false;
            }

            var processName = process.ProcessName;
            process.Kill(entireProcessTree: true);

            _logger.LogInformation(
                "Processo {ProcessName} (PID: {ProcessId}) encerrado com sucesso.",
                processName,
                processId);

            return true;
        }
        catch (ArgumentException)
        {
            // Race condition esperada: processos curtos podem nascer e morrer antes do Kill() chegar
            _logger.LogDebug("Processo PID {ProcessId} já não estava mais em execução.", processId);
            return false;
        }
        catch (InvalidOperationException)
        {
            _logger.LogDebug("Processo PID {ProcessId} já havia sido finalizado.", processId);
            return false;
        }
        catch (Win32Exception ex)
        {
            _logger.LogWarning(ex, "Sem permissão para encerrar o processo PID {ProcessId}.", processId);
            return false;
        }
    }
}