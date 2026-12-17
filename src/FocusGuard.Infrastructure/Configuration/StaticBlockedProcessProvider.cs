using FocusGuard.Core.Interfaces;

namespace FocusGuard.Infrastructure.Configuration;

public sealed class StaticBlockedProcessProvider : IBlockedProcessProvider
{
    private readonly IReadOnlyCollection<string> _blockedProcesses;

    public StaticBlockedProcessProvider(IEnumerable<string> blockedProcesses)
    {
        _blockedProcesses = blockedProcesses.ToArray();
    }

    public IReadOnlyCollection<string> GetBlockedProcessNames() => _blockedProcesses;
}