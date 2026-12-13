using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;

namespace Luna;

internal partial class Settings : Window
{
    static Settings? current;
    internal static bool FocusExisting()
    {
        if (current == null) return false;
        current.Activate();
        return true;
    }
    internal static void Edit(Window? owner)
    {
        try
        {
            var dialog = current = new Settings(Tray.LoginEnabled,Desk.TraditionalEnabled);
            if (owner != null)
            {
                dialog.Owner = owner;
                dialog.ShowInTaskbar = false;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            dialog.ShowDialog();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message,"Luna"); }
        finally { current = null; }
    }
    bool busy;
    internal Settings(bool login, bool traditional)
    {
        InitializeComponent();
        Login.IsChecked = login;
        Traditional.IsChecked = traditional;
        Closing += (_,e) => e.Cancel = busy;
        PreviewKeyDown += (_,e) => {
            if (e.Key == Key.Escape) { e.Handled = true; Close(); }
        };
    }
    void Dismiss(object sender, RoutedEventArgs e) => Close();
    void MoveWindow(object sender, MouseButtonEventArgs e) => DragMove();
    void Error(Exception ex) => MessageBox.Show(this,ex.Message,"Luna",MessageBoxButton.OK,MessageBoxImage.Warning);
    void ToggleStartup(object sender,RoutedEventArgs e)
    {
        try { Tray.SetLogin(Login.IsChecked == true); }
        catch (Exception ex) { Login.IsChecked = Login.IsChecked != true; Error(ex); }
    }
    void OpenDirectory(object sender,RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(Desk.WeaselUser) { UseShellExecute=true }); }
        catch (Exception ex) { Error(ex); }
    }
    async void Redeploy(object sender,RoutedEventArgs e) => await Apply(null);
    async void ToggleTraditional(object sender,RoutedEventArgs e) => await Apply(Traditional.IsChecked);
    async Task Apply(bool? traditional)
    {
        if (busy) return;
        busy = true;
        Deploy.IsEnabled = Traditional.IsEnabled = false;
        Deploy.Content = "部署中…";
        try
        {
            bool initial = !File.Exists(Path.Combine(Desk.WeaselUser,"luna_local.schema.yaml"));
            await Task.Run(() => Desk.DeployWeasel(traditional));
            if (initial && Login.IsChecked == true) Tray.Enable();
        }
        catch (Exception ex) { Error(ex); }
        finally
        {
            Traditional.IsChecked = Desk.TraditionalEnabled;
            busy = false;
            Deploy.Content = "重新部署";
            Deploy.IsEnabled = Traditional.IsEnabled = true;
        }
    }
}
