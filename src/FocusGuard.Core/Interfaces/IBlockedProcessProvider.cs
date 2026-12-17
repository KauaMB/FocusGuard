namespace FocusGuard.Core.Interfaces;

public interface IBlockedProcessProvider
{
    IReadOnlyCollection<string> GetBlockedProcessNames();
}