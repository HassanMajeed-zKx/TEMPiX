using System.IO;
using System.Windows;
using System.Diagnostics;
using ResNetConnect.Models;
using ResNetConnect.Services;
using ResNetConnect.Views;

namespace ResNetConnect;
public partial class App : Application
{
    private SingleInstanceService? instance;
    private bool activationPending;
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--verify-protection"])
        { Shutdown(await ProtectionVerification.RunAsync()); return; }
        if (e.Args.Length >= 4 && e.Args[0] == "--gateway-arp-batch")
        { try { Shutdown(await ArpProbe.RunBatchHelperAsync(e.Args[1], uint.Parse(e.Args[2]), e.Args[3..])); } catch { Shutdown(2); } return; }
        if (e.Args is ["--verify-gateways"])
        { Shutdown(await GatewayVerification.RunAsync()); return; }
        if (e.Args is ["--verify-recovery-owner"])
        { Console.WriteLine("READY"); Console.Out.Flush(); await Task.Delay(60000); Shutdown(); return; }
        if (e.Args is ["--verify-recovery"])
        { Shutdown(await RecoveryVerification.RunAsync()); return; }
        if (e.Args is ["--gateway-arp", var arpSource, var arpTarget, var arpIndex])
        { try { Shutdown(ArpProbe.RunGatewayHelper(arpSource, arpTarget, uint.Parse(arpIndex))); } catch { Shutdown(2); } return; }
        if (e.Args is ["--recovery-watch"])
        { Shutdown(await RecoveryProtection.WatchAsync()); return; }
        if (e.Args is ["--recover"])
        { Shutdown(await RecoveryProtection.RecoverAsync()); return; }
        if (e.Args is ["--verify-instance-client", var suffix])
        {
            using var client = new SingleInstanceService(suffix);
            Shutdown(client.IsPrimary ? 1 : 0); return;
        }
        if (e.Args.Contains("--verify-lifecycle"))
        { Shutdown(await LifecycleVerification.RunAsync()); return; }
        if (e.Args is ["--arp-probe", var source, var destination])
        {
            try { Shutdown(ArpProbe.RunHelper(source, destination)); }
            catch { Shutdown(2); }
            return;
        }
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
        if (!new WindowsNetworkBackend().IsAdministrator)
        { MessageBox.Show("ResNet Connect requires administrator privileges. Open ResNetConnect.exe and accept the Windows elevation prompt."); Shutdown(); return; }
        if (e.Args is ["--wait-for-process", var pid] && int.TryParse(pid, out int parent))
        {
            try { using var previous = Process.GetProcessById(parent); await previous.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15)); }
            catch (ArgumentException) { }
            catch (Exception ex) { MessageBox.Show($"Could not wait for the previous instance: {ex.Message}"); Shutdown(); return; }
        }
        try
        {
            instance = new SingleInstanceService();
            if (!instance.IsPrimary) { Shutdown(); return; }
            instance.ActivationRequested += ActivateExisting;
        }
        catch (Exception ex) { MessageBox.Show($"Cannot obtain the application safety lock: {ex.Message}"); Shutdown(); return; }
        try
        {
            await RecoveryProtection.RecoverOrThrowAsync();
            if (File.Exists(RecoveryProtection.JournalPath)) throw new InvalidOperationException("A previous connection still owns the recovery snapshot. Wait for its recovery process or exit the previous app.");
        }
        catch (Exception ex) { MessageBox.Show("Pending network recovery could not be completed. New connections are blocked.\n" + ex.Message, "ResNet Connect — Recovery required"); Shutdown(); return; }
        var disclaimer = new DisclaimerWindow();
        MainWindow = disclaimer;
        if (disclaimer.ShowDialog() != true) { Shutdown(); return; }
        var state = new ApplicationState();
        string? error = null;
        try { state.Configuration = await ConfigurationLoader.LoadAsync(Path.Combine(AppContext.BaseDirectory, "hostels.json")); }
        catch (Exception ex) { error = $"Cannot load hostels.json beside the application.\n{ex.Message}\nCorrect the original file and restart. No fallback configuration was loaded."; }
        var main = new MainWindow(state, error);
        MainWindow = main;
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
        if (MainWindow is MainWindow main)
        {
            // A WPF session-ending callback cannot await. Defer logout while the same Exit task restores.
            e.Cancel = true;
            _ = main.RequestExitAsync();
        }
        base.OnSessionEnding(e);
    }
}
