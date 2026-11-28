using System.Net;

using KnfxHub.App.Services;
using KnfxHub.App.ViewModels;
using KnfxHub.Core.Adb;
using KnfxHub.Core.Android;
using KnfxHub.Core.Dependencies;
using KnfxHub.Core.Devices;
using KnfxHub.Core.Accounts;
using KnfxHub.Core.Hotkeys;
using KnfxHub.Core.Localization;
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
using KnfxHub.Infrastructure.Processes;
using KnfxHub.Infrastructure.Storage;
using KnfxHub.Infrastructure.Updates;
using KnfxHub.Mac.Pc;
using KnfxHub.Mac.Platform;
using KnfxHub.Mac.Views;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Serilog;

namespace KnfxHub.Mac;

/// <summary>
/// The PC's composition (src/KnfxHub.App/AppServices.cs), service for
/// service, with the Mac's own where Windows has its: window control
/// through the Accessibility API, the dialogs, the web view, adb and scrcpy
/// from the manifest's macOS archives, updates through the release's
/// KnfxHub-mac.zip. Left out: desktop shortcuts. Every service a shared type
/// takes must be registered here: MacServicesTests checks it.
/// </summary>
internal static class MacServices
{
    public static ServiceProvider Build(AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        paths.EnsureCreated();

        // The PC's logger (App.xaml.cs BuildHost), minus its debugger sink:
        // the launch identifier on every line is what lets a problem report
        // take only the current session from a day's file, and the lines
        // are written in the player's language.
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Session", KnfxHub.Core.Diagnostics.AppSession.Id)
            .WriteTo.File(
                new KnfxHub.Infrastructure.Diagnostics.LocalizedLogFormatter(
                    "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Session}] "
                    + "{SourceContext} {Message:lj}{NewLine}{Exception}",
                    System.Globalization.CultureInfo.InvariantCulture),
                Path.Combine(paths.LogsDirectory, "knfxhub-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                fileSizeLimitBytes: 8 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                shared: true)
            .CreateLogger();

        var services = new ServiceCollection();

        services.AddLogging(builder => builder.AddSerilog(dispose: true));

        // Locations and persistence.
        services.AddSingleton<IAppPaths>(paths);
        services.AddSingleton(CreateStore<AppSettingsDocument>(paths.SettingsFile));
        services.AddSingleton(CreateStore<DeviceRegistryDocument>(paths.DevicesFile));
        services.AddSingleton<SettingsService>();

        // Process execution.
        services.AddSingleton<IProcessRunner, ProcessRunner>();
        services.AddSingleton<IProcessLauncher, ProcessLauncher>();

        // Third-party components. On macOS and Linux x86_64 the manifest's
        // archives, downloaded on first need as on the PC, the copy the player
        // installed only when that download fails; scrcpy is always handed
        // this adb. On Linux ARM, with no official archive, the player's
        // install only.
        services.AddSingleton(_ => new HttpClient { Timeout = TimeSpan.FromMinutes(10) });
        services.AddSingleton<IDependencyProvisioner, ArchiveDependencyProvisioner>();

        if (OperatingSystem.IsMacOS())
        {
            services.AddSingleton<IAdbLocator>(provider => Provisioned(
                provider,
                DependencyManifest.PlatformToolsMacKey,
                new InstalledTool("adb", Strings.Format("InstallWithBrew", "android-platform-tools"))));
            services.AddSingleton<IScrcpyLocator>(provider => Provisioned(
                provider,
                DependencyManifest.ScrcpyMacKey,
                new InstalledTool("scrcpy", Strings.Format("InstallWithBrew", "scrcpy"))));
        }
        else if (MacToolPreparation.LinuxArchivesFit)
        {
            var linuxHint = Strings.Get("InstallLinuxTools");
            services.AddSingleton<IAdbLocator>(provider => Provisioned(
                provider, DependencyManifest.PlatformToolsLinuxKey, new InstalledTool("adb", linuxHint)));
            services.AddSingleton<IScrcpyLocator>(provider => Provisioned(
                provider, DependencyManifest.ScrcpyLinuxKey, new InstalledTool("scrcpy", linuxHint)));
        }
        else
        {
            var linuxHint = Strings.Get("InstallLinuxToolsArm");
            services.AddSingleton<IAdbLocator>(new InstalledTool("adb", linuxHint));
            services.AddSingleton<IScrcpyLocator>(new InstalledTool("scrcpy", linuxHint));
        }

        services.AddSingleton<MacToolPreparation>();

        // Phones.
        services.AddSingleton<AdbClient>();
        services.AddSingleton<IAdbClient>(provider => OperatingSystem.IsMacOS()
            ? new BonjourAdbClient(provider.GetRequiredService<AdbClient>())
            : provider.GetRequiredService<AdbClient>());
        services.AddSingleton<IDeviceRegistry, DeviceRegistry>();
        services.AddSingleton<IUsbEnumerationInspector, MacUsbInspector>();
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
        // macOS's own (libKnfxHubMac.dylib); on Linux passive stand-ins.
        if (OperatingSystem.IsMacOS())
        {
            services.AddSingleton<IWindowController, MacWindowController>();
            services.AddSingleton<IHotkeyRegistrar, MacHotkeyRegistrar>();
        }
        else
        {
            services.AddSingleton<IWindowController, PassiveWindowController>();
            services.AddSingleton<IHotkeyRegistrar, PassiveHotkeyRegistrar>();
        }

        services.AddSingleton<WindowManagerService>();

        // Updates, as the PC's: the same releases, the Mac's archive in
        // them. Its own client: a sixty-megabyte archive does not download
        // in the time allotted to a web page. Off a bundle (a development
        // build), nothing is offered; Linux is told of the version, which
        // its install command puts in place.
        services.AddSingleton<IReleaseSource>(provider => new GitHubReleaseSource(
            new HttpClient { Timeout = TimeSpan.FromMinutes(10) },
            ReleaseChannel.Owner,
            ReleaseChannel.Repository,
            provider.GetRequiredService<ILogger<GitHubReleaseSource>>(),
            OperatingSystem.IsMacOS() ? BundleUpdateService.Asset : "KnfxHub-linux-x64.tar.gz"));
        services.AddSingleton(provider => new BundleUpdateService(
            provider.GetRequiredService<IReleaseSource>(),
            provider.GetRequiredService<IAppPaths>(),
            provider.GetRequiredService<IProcessRunner>(),
            ReleaseParser.Normalize(ReleaseParser.VersionOf(
                System.Reflection.Assembly.GetEntryAssembly()
                    ?.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                    .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                    .FirstOrDefault()
                    ?.InformationalVersion
                    .Split('+')[0])),
            OperatingSystem.IsMacOS()
                ? BundleUpdateService.BundleOf(Environment.ProcessPath, File.Exists)
                : string.Empty,
            provider.GetRequiredService<ILogger<BundleUpdateService>>(),
            announceOnly: OperatingSystem.IsLinux()));

        // Interface.
        services.AddSingleton<IDialogService, MacDialogService>();
        services.AddSingleton<DiagnosticReporter>();
        services.AddSingleton<GameLauncher>();
        services.AddSingleton<WindowPlacements>();
        services.AddSingleton<InstanceListViewModel>();
        services.AddSingleton<ConfiguratorViewModel>();
        services.AddTransient<AddDeviceViewModel>();
        services.AddTransient<AddDeviceWindow>();
        services.AddTransient<HelpViewModel>();
        services.AddTransient<HelpWindow>();
        services.AddTransient<SleepHelpViewModel>();
        services.AddTransient<SleepHelpWindow>();
        services.AddTransient<InputHelpViewModel>();
        services.AddTransient<InputHelpWindow>();
        services.AddTransient<HotkeyEditorViewModel>();
        services.AddTransient<Views.HotkeyEditorWindow>();

        // A missing registration fails at launch, not on the first click.
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    private static ProvisionedTool Provisioned(IServiceProvider provider, string key, InstalledTool fallback) =>
        new(
            provider.GetRequiredService<IDependencyProvisioner>(),
            DependencyManifest.Get(key),
            fallback,
            provider.GetRequiredService<ILogger<ProvisionedTool>>());

    private static Func<IServiceProvider, IDocumentStore<T>> CreateStore<T>(string path)
        where T : class, new() =>
        provider => new JsonDocumentStore<T>(
            path,
            provider.GetRequiredService<ILoggerFactory>().CreateLogger($"Store.{typeof(T).Name}"));
}
