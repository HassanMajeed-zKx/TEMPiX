using System.IO;
using System.Windows;
using ResNetConnect.Models;
using ResNetConnect.Services;
using ResNetConnect.Views;

namespace ResNetConnect;
public partial class App : Application
{
    private SingleInstanceService? instance;
    private bool activationPending;
    private bool handlingUiFailure;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Length >= 4 && e.Args[0] == "--gateway-arp-batch")
        { try { Shutdown(await ArpProbe.RunBatchHelperAsync(e.Args[1], uint.Parse(e.Args[2]), e.Args.Skip(3).ToArray())); } catch { Shutdown(2); } return; }
        if (e.Args is ["--verify-release"])
        { try { Shutdown(await ReleaseVerification.RunAsync()); } catch (Exception ex) { Console.WriteLine("FAIL: " + ex); Shutdown(1); } return; }
#if VERIFICATION
        if (e.Args is ["--verify-https"] or ["--verify-https-live"])
        { Shutdown(await HttpsTransportVerification.RunAsync(e.Args[0] == "--verify-https-live")); return; }
        if (e.Args is ["--verify-shell"])
        {
            try
            {
                BrowserLauncher.WithDesktopShell(_ => Console.WriteLine("PASS: Connected to the interactive unelevated Windows shell without opening a browser."));
                Shutdown(0);
            }
            catch (Exception ex) { Console.WriteLine("FAIL: " + ex.Message); Shutdown(1); }
            return;
        }
        if (e.Args is ["--verify-published", var releaseExecutable])
        {
            try
            {
                using var check = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                    Path.GetFullPath(releaseExecutable), "--verify-release") { UseShellExecute = true });
                await check.WaitForExitAsync();
                Shutdown(check.ExitCode);
            }
            catch (Exception ex) { Console.WriteLine(ex.Message); Shutdown(1); }
            return;
        }
        if (e.Args is ["--verify-speed"] or ["--verify-speed-live"])
        { Shutdown(await SpeedTestVerification.RunAsync(e.Args[0] == "--verify-speed-live")); return; }
        if (e.Args is ["--verify-restoration"])
        { Shutdown(await RestorationVerification.RunAsync()); return; }
        if (e.Args is ["--verify-close-processes"])
        { try { Shutdown(await ShutdownProcessVerification.RunParentAsync()); } catch (Exception ex) { Console.WriteLine("FAIL: " + ex); Shutdown(1); } return; }
        if (e.Args is ["--verify-close-child", var closeMode] && ShutdownProcessVerification.IsMode(closeMode))
        { await ShutdownProcessVerification.RunChildAsync(closeMode); return; }
        if (e.Args is ["--preview-release"])
        {
            var configuration = await ConfigurationLoader.LoadEmbeddedAsync();
            var adapter = new EthernetAdapter("{C7A6F970-5B57-465C-9B1A-76C613AE1347}", "Simulated Ethernet", "Preview", false);
            var snapshot = new AdapterSnapshot(adapter.Id, adapter.Name, true, [], [], true, []);
            var preview = new MainWindow(new ApplicationState { Configuration = configuration }, null, new EngineVerification.FakeBackend(snapshot),
                new EngineVerification.FakeBrowser(new EngineVerification.FakeBackend(snapshot)), null, (_, _) => { }, _ => false);
            preview.Title = "TEMPiX — UI preview (simulated adapter)";
            preview.Show(); preview.ApplyAdapterDiscovery([adapter]);
            MainWindow = preview; ShutdownMode = ShutdownMode.OnMainWindowClose;
            return;
        }
        if (e.Args is ["--benchmark-live"])
        { Shutdown(await LiveConnectionBenchmark.LaunchAsync()); return; }
        if (e.Args is ["--benchmark-restoration"])
        { Shutdown(await LiveConnectionBenchmark.LaunchAsync(restorationOnly: true)); return; }
        if (e.Args is ["--verify-protection-elevated"])
        { Shutdown(await LiveConnectionBenchmark.LaunchAsync(true)); return; }
        if (e.Args is ["--benchmark-live-worker", var benchmarkPipe, var benchmarkParent, var benchmarkMode] && int.TryParse(benchmarkParent, out int benchmarkParentId) && benchmarkMode is "protection" or "connection" or "restoration")
        { Shutdown(await LiveConnectionBenchmark.WorkerAsync(benchmarkPipe, benchmarkParentId, benchmarkMode == "protection", benchmarkMode == "restoration")); return; }
        if (e.Args is ["--verify-optimization"])
        { Shutdown(await OptimizationVerification.RunAsync()); return; }
        if (e.Args is ["--benchmark-optimized"])
        { Shutdown(await ConnectionBenchmark.RunAsync("OPTIMIZED")); return; }
        if (e.Args is ["--benchmark-current"])
        { Shutdown(await ConnectionBenchmark.RunAsync("BASELINE")); return; }
        if (e.Args is ["--verify-protection"])
        { Shutdown(await ProtectionVerification.RunAsync()); return; }
        if (e.Args is ["--verify-gateways"])
        { Shutdown(await GatewayVerification.RunAsync()); return; }
        if (e.Args is ["--verify-recovery-owner"])
        { Console.WriteLine("READY"); Console.Out.Flush(); await Task.Delay(60000); Shutdown(); return; }
        if (e.Args is ["--verify-recovery"])
        { Shutdown(await RecoveryVerification.RunAsync()); return; }
        if (e.Args is ["--verify-instance-client", var suffix])
        {
            using var client = new SingleInstanceService(suffix);
            Shutdown(client.IsPrimary ? 1 : 0); return;
        }
        if (e.Args.Contains("--verify-lifecycle"))
        { Shutdown(await LifecycleVerification.RunAsync()); return; }
        if (e.Args.Contains("--verify-engine"))
        { Shutdown(await EngineVerification.RunAsync()); return; }
        if (e.Args.Contains("--verify-adapter-readonly"))
        { Shutdown(await AdapterVerification.RunAsync()); return; }
        if (e.Args.Contains("--verify"))
        {
            Environment.ExitCode = await Verification.RunAsync();
            Shutdown(Environment.ExitCode);
            return;
        }
#endif
        if (!new WindowsNetworkBackend().IsAdministrator)
        { MessageBox.Show("TEMPiX requires administrator privileges. Open TEMPiX.exe and accept the Windows elevation prompt."); Shutdown(); return; }
        try
        {
            instance = new SingleInstanceService();
            if (!instance.IsPrimary) { Shutdown(); return; }
            instance.ActivationRequested += ActivateExisting;
        }
        catch (Exception ex) { MessageBox.Show($"Cannot obtain the application safety lock: {ex.Message}"); Shutdown(); return; }
        try
        {
            await RecoveryProtection.RefreshInstalledScriptAsync();
            try { await RecoveryProtection.RecoverOrThrowAsync(); }
            catch (LegacyRecoveryConsentRequiredException ex)
            {
                var adapter = ex.Pending.Original;
                var choice = MessageBox.Show($"An older session left a pending recovery record for {adapter.Name} ({adapter.Id}).\n\n" +
                    "Reset this Ethernet adapter to DHCP and automatic DNS? This replaces any custom IPv4 address, default gateway and DNS settings on this adapter. " +
                    "Choose No to keep the record and exit without changing the adapter.", "TEMPiX — Previous session recovery",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
                if (choice != MessageBoxResult.Yes) { Shutdown(); return; }
                await RecoveryProtection.RecoverOrThrowAsync(ex.Pending.SessionId);
            }
            if (File.Exists(RecoveryProtection.JournalPath)) throw new InvalidOperationException("A previous connection still owns the recovery snapshot. Wait for its recovery process or exit the previous app.");
        }
        catch (Exception ex) { MessageBox.Show("Pending network recovery could not be completed. New connections are blocked.\n" + ex.Message, "TEMPiX — Recovery required"); Shutdown(); return; }
        var disclaimer = new DisclaimerWindow();
        MainWindow = disclaimer;
        if (disclaimer.ShowDialog() != true) { Shutdown(); return; }
        var state = new ApplicationState();
        string? error = null;
        try { state.Configuration = await ConfigurationLoader.LoadEmbeddedAsync(); }
        catch (Exception ex) { error = $"Cannot load the embedded hostel configuration.\n{ex.Message}\nObtain a complete release build. No fallback configuration was loaded."; }
        var main = new MainWindow(state, error);
        MainWindow = main;
        DispatcherUnhandledException += (_, failure) =>
        {
            if (handlingUiFailure) return; // The independent watchdog handles repeated/fatal UI failures.
            handlingUiFailure = true;
            failure.Handled = true;
            Dispatcher.BeginInvoke(new Action(() => _ = main.RequestExitAsync()));
        };
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        main.Show();
        if (activationPending) main.RestoreFromTray();
    }
    private void ActivateExisting()
    {
        activationPending = true;
        if (MainWindow is MainWindow main) main.RestoreFromTray();
        else if (MainWindow is { IsVisible: true } window) { window.WindowState = WindowState.Normal; window.Activate(); }
    }
    protected override void OnExit(ExitEventArgs e) { instance?.Dispose(); base.OnExit(e); }
    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        if (MainWindow is MainWindow { HasNetworkWork: true } main)
        {
            // A WPF session-ending callback cannot await. Defer logout while the same Exit task restores.
            e.Cancel = true;
            Dispatcher.BeginInvoke(new Action(() => _ = main.RequestExitAsync()));
        }
        base.OnSessionEnding(e);
    }
}
