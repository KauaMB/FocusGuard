namespace FocusGuard.Core.Interfaces;

public interface IProcessTerminator
{
    bool Terminate(int processId);
} 