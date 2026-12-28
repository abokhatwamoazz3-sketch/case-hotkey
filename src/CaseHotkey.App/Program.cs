namespace CaseHotkey.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\case-hotkey-single-instance", out var first);
        if (!first)
        {
            MessageBox.Show("case-hotkey is already running. Look for the \"Aa\" icon in the tray.", "case-hotkey");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayContext());
    }
}
