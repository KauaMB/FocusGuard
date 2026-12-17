namespace FocusGuard.Core.Interfaces;

public interface IAlertNotifier
{
    void NotifyBlocked(string processName);
}