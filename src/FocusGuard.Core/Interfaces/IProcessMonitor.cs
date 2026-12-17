using FocusGuard.Core.Models;

namespace FocusGuard.Core.Interfaces;

public interface IProcessMonitor : IDisposable
{
    event Action<DetectedProcess>? ProcessStarted;
    void Start();
    void Stop();
}