using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using KnfxHub.App.Services;
using KnfxHub.App.ViewModels;
using KnfxHub.App.Windows;
using KnfxHub.Core.Accounts;
using KnfxHub.Core.Adb;
using KnfxHub.Core.Android;
using KnfxHub.Core.Dependencies;
using KnfxHub.Core.Devices;
using KnfxHub.Core.Hotkeys;
using KnfxHub.Core.Processes;
using KnfxHub.Core.Scrcpy;
using KnfxHub.Core.Sessions;
using KnfxHub.Core.Settings;
using KnfxHub.Core.Storage;
using KnfxHub.Core.Updates;
using KnfxHub.Core.Users;
using KnfxHub.Core.Windows;
using KnfxHub.Infrastructure.Adb;
using KnfxHub.Infrastructure.Android;
using KnfxHub.Infrastructure.Dependencies;
using KnfxHub.Infrastructure.Devices;
using KnfxHub.Infrastructure.Hotkeys;
using KnfxHub.Infrastructure.Processes;
using KnfxHub.Infrastructure.Scrcpy;
using KnfxHub.Infrastructure.Storage;
using KnfxHub.Infrastructure.Updates;
using KnfxHub.Infrastructure.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace KnfxHub.App;

/// <summary>
/// Service composition. A single place describes how the pieces
/// fit together.
/// </summary>
public static class AppServices
{
    public static IServiceCollection AddKnfxHub(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Locations and persistence.
        services.AddSingleton<IAppPaths>(_ =>
        {
            var paths = new AppPaths();
            paths.EnsureCreated();
            return paths;
        });

        services.AddSingleton(CreateStore<AppSettingsDocument>(p => p.SettingsFile));
        services.AddSingleton(CreateStore<DeviceRegistryDocument>(p => p.DevicesFile));

        services.AddSingleton<SettingsService>();

        // Process execution.
        services.AddSingleton<IProcessRunner, ProcessRunner>();
        services.AddSingleton<IProcessLauncher, ProcessLauncher>();

        // Third-party components.
        services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromMinutes(10) });
        services.AddSingleton<IDependencyProvisioner, ArchiveDependencyProvisioner>();

        // Updates, from the repository's releases (back on 2026-11-28, once
        // the repository existed). Its own client: a sixty-megabyte
        // executable does not download in the time allotted to a web page.
        services.AddSingleton<IReleaseSource>(provider => new GitHubReleaseSource(
            new HttpClient { Timeout = TimeSpan.FromMinutes(10) },
            ReleaseChannel.Owner,
            ReleaseChannel.Repository,
            provider.GetRequiredService<ILogger<GitHubReleaseSource>>()));
        services.AddSingleton(_ => new UpdateTarget(
            ReleaseParser.Normalize(ReleaseParser.VersionOf(
                Assembly.GetEntryAssembly()
                    ?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                    ?.InformationalVersion
                    .Split('+')[0])),
            Environment.ProcessPath ?? string.Empty));
        services.AddSingleton<UpdateService>();
        services.AddSingleton<WebViewEnvironment>();
        services.AddSingleton<IShortcutWriter, Win32ShortcutWriter>();

        services.AddSingleton<IAdbLocator, AdbLocator>();
        services.AddSingleton<SdlFocusFix>();
        services.AddSingleton<IScrcpyLocator, ScrcpyLocator>();
        services.AddSingleton<ToolPreparation>();

        // Phones.
        services.AddSingleton<IAdbClient, AdbClient>();
        services.AddSingleton<IDeviceRegistry, DeviceRegistry>();
        services.AddSingleton<IUsbEnumerationInspector, WindowsUsbInspector>();
        services.AddSingleton<DeviceDiscoveryService>();
        services.AddSingleton<IAddressProbe, TcpAddressProbe>();
        services.AddSingleton<AdbDeviceWatch>();
        services.AddSingleton<DevicePairingService>();
        services.AddSingleton<DeviceReconnectService>();
        services.AddSingleton<AndroidUserService>();

        // Game.
        services.AddSingleton<AppInstanceService>();
        services.AddSingleton<IAppIconProvider, AppIconProvider>();
        services.AddSingleton<IAppLauncher, AndroidAppLauncher>();
        services.AddSingleton<AppRestartService>();
        services.AddSingleton<ScrcpySessionManager>();

        // Windows and shortcuts.
        services.AddSingleton<IWindowController, Win32WindowController>();
        services.AddSingleton<WindowManagerService>();
        services.AddSingleton<IHotkeyRegistrar, Win32HotkeyRegistrar>();

        // Interface.
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<DiagnosticReporter>();
        services.AddSingleton<GameLauncher>();

        services.AddSingleton<InstanceListViewModel>();
        services.AddTransient<AddDeviceViewModel>();
        services.AddTransient<AddDeviceWindow>();
        services.AddTransient<HelpViewModel>();
        services.AddTransient<HelpWindow>();
        services.AddTransient<SleepHelpViewModel>();
        services.AddTransient<SleepHelpWindow>();
        services.AddTransient<InputHelpViewModel>();
        services.AddTransient<InputHelpWindow>();
        services.AddSingleton<WindowPlacements>();

        services.AddTransient<HotkeyEditorViewModel>();
        services.AddTransient<HotkeyEditorWindow>();
        services.AddSingleton<ConfiguratorViewModel>();
        services.AddSingleton<ConfiguratorWindow>();

        return services;
    }

    /// <summary>Builds a JSON store for a given document.</summary>
    private static Func<IServiceProvider, IDocumentStore<T>> CreateStore<T>(Func<IAppPaths, string> path)
        where T : class, new() =>
        provider => new JsonDocumentStore<T>(
            path(provider.GetRequiredService<IAppPaths>()),
            provider.GetRequiredService<ILoggerFactory>().CreateLogger($"Store.{typeof(T).Name}"));

}
