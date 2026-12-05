using System.Windows;
using Microsoft.Win32;
using Sms.Debugger.ViewModels;

namespace Sms.Debugger;

public partial class MainWindow : Window
{
    private MasterSystem? _machine;

    public MainWindow()
    {
        InitializeComponent();
        var arguments = Environment.GetCommandLineArgs();
        if (arguments.Length > 1)
        {
            Loaded += (_, _) => LoadRom(arguments[1]);
        }
    }

    private DebugViewModel Debugger => (DebugViewModel)DebuggerView.DataContext;

    private void OpenRom(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Master System ROM (*.sms)|*.sms|All files|*.*" };
        if (dialog.ShowDialog(this) == true)
        {
            LoadRom(dialog.FileName);
        }
    }

    private void LoadRom(string path)
    {
        try
        {
            _machine = new MasterSystem(Cartridge.FromFile(path)) { GenerateAudio = false };
            Debugger.AttachMachine(_machine);
            ResetButton.IsEnabled = true;
            Title = "Master System — " + System.IO.Path.GetFileName(path);
            Status.Text = System.IO.Path.GetFullPath(path);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.ToString(), "Emulation error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ResetMachine(object sender, RoutedEventArgs e)
    {
        if (_machine is null)
        {
            return;
        }

        _machine.Reset();
        Debugger.AttachMachine(_machine);
    }
}
