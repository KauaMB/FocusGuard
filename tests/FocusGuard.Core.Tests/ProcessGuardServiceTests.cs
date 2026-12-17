using FocusGuard.Core.Interfaces;
using FocusGuard.Core.Models;
using FocusGuard.Core.Services;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace FocusGuard.Core.Tests;

public sealed class ProcessGuardServiceTests
{
    private readonly IBlockedProcessProvider _blockedProcessProvider = Substitute.For<IBlockedProcessProvider>();
    private readonly IProcessTerminator _processTerminator = Substitute.For<IProcessTerminator>();
    private readonly IAlertNotifier _alertNotifier = Substitute.For<IAlertNotifier>();
    private readonly TimeProvider _timeProvider = Substitute.For<TimeProvider>();
    private readonly ILogger<ProcessGuardService> _logger = Substitute.For<ILogger<ProcessGuardService>>();

    private DateTimeOffset _currentTime = new(2026, 12, 16, 22, 0, 0, TimeSpan.Zero);
    private readonly ProcessGuardService _sut;

    public ProcessGuardServiceTests()
    {
        _timeProvider.GetUtcNow().Returns(_ => _currentTime);
        _sut = new ProcessGuardService(
            _blockedProcessProvider,
            _processTerminator,
            _alertNotifier,
            _timeProvider,
            _logger,
            TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void HandleProcessDetected_WhenProcessIsNotBlocked_ShouldNotTerminateOrNotify()
    {
        _blockedProcessProvider.GetBlockedProcessNames().Returns(["steam", "RobloxPlayerBeta"]);

        var result = _sut.HandleProcessDetected(new DetectedProcess(1234, "chrome.exe"));

        Assert.False(result);
        _processTerminator.DidNotReceive().Terminate(Arg.Any<int>());
        _alertNotifier.DidNotReceive().NotifyBlocked(Arg.Any<string>());
    }

    [Fact]
    public void HandleProcessDetected_WhenProcessIsBlocked_ShouldTerminateAndNotify()
    {
        _blockedProcessProvider.GetBlockedProcessNames().Returns(["RobloxPlayerBeta"]);
        _processTerminator.Terminate(4242).Returns(true);

        var result = _sut.HandleProcessDetected(new DetectedProcess(4242, "RobloxPlayerBeta.exe"));

        Assert.True(result);
        _processTerminator.Received(1).Terminate(4242);
        _alertNotifier.Received(1).NotifyBlocked("RobloxPlayerBeta.exe");
    }

    [Theory]
    [InlineData("steam", "STEAM.EXE")]
    [InlineData("RobloxPlayerBeta.exe", "robloxplayerbeta")]
    [InlineData("  cs2.exe  ", "CS2.exe")]
    public void HandleProcessDetected_WhenCasingAndExeExtensionDiffer_ShouldNormalizeAndBlock(
        string configuredName,
        string detectedName)
    {
        _blockedProcessProvider.GetBlockedProcessNames().Returns([configuredName]);
        _processTerminator.Terminate(999).Returns(true);

        var result = _sut.HandleProcessDetected(new DetectedProcess(999, detectedName));

        Assert.True(result);
        _processTerminator.Received(1).Terminate(999);
        _alertNotifier.Received(1).NotifyBlocked(detectedName);
    }

    [Fact]
    public void HandleProcessDetected_WhenTriggeredAgainWithinCooldown_ShouldTerminateBothButNotifyOnlyOnce()
    {
        _blockedProcessProvider.GetBlockedProcessNames().Returns(["steam"]);
        _processTerminator.Terminate(Arg.Any<int>()).Returns(true);

        _sut.HandleProcessDetected(new DetectedProcess(1001, "steam.exe"));
        _currentTime = _currentTime.AddSeconds(2);
        _sut.HandleProcessDetected(new DetectedProcess(1002, "steam.exe"));

        _processTerminator.Received(1).Terminate(1001);
        _processTerminator.Received(1).Terminate(1002);
        _alertNotifier.Received(1).NotifyBlocked("steam.exe");
    }

    [Fact]
    public void HandleProcessDetected_WhenTriggeredAfterCooldownExpires_ShouldNotifyAgain()
    {
        _blockedProcessProvider.GetBlockedProcessNames().Returns(["steam"]);
        _processTerminator.Terminate(Arg.Any<int>()).Returns(true);

        _sut.HandleProcessDetected(new DetectedProcess(1001, "steam.exe"));
        _currentTime = _currentTime.AddSeconds(6);
        _sut.HandleProcessDetected(new DetectedProcess(1002, "steam.exe"));

        _alertNotifier.Received(2).NotifyBlocked("steam.exe");
    }

    [Fact]
    public void HandleProcessDetected_WhenTerminationFails_ShouldNotNotify()
    {
        _blockedProcessProvider.GetBlockedProcessNames().Returns(["steam"]);
        _processTerminator.Terminate(777).Returns(false);

        var result = _sut.HandleProcessDetected(new DetectedProcess(777, "steam.exe"));

        Assert.False(result);
        _alertNotifier.DidNotReceive().NotifyBlocked(Arg.Any<string>());
    }
}