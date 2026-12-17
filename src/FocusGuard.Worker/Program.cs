using FocusGuard.Core.Interfaces;
using FocusGuard.Core.Services;
using FocusGuard.Infrastructure.Configuration;
using FocusGuard.Infrastructure.Monitoring;
using FocusGuard.Infrastructure.Notifications;
using FocusGuard.Infrastructure.Termination;
using FocusGuard.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IBlockedProcessProvider>(_ =>
    new StaticBlockedProcessProvider(["notepad"]));
builder.Services.AddSingleton<IProcessMonitor, WmiProcessMonitor>();
builder.Services.AddSingleton<IProcessTerminator, WindowsProcessTerminator>();
builder.Services.AddSingleton<IAlertNotifier, LoggingAlertNotifier>();
builder.Services.AddSingleton<ProcessGuardService>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();