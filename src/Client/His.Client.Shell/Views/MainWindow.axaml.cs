using Avalonia.Controls;
using Avalonia.Input;
using His.Client.Shell.ViewModels;

namespace His.Client.Shell.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        KeyDown += OnWindowKeyDown;
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.K)
        {
            vm.OpenCmdPaletteCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.CloseCmdPaletteCommand.Execute(null);
            vm.CloseCriticalModalCommand.Execute(null);
            vm.CloseAlertModalCommand.Execute(null);
        }
        else if (e.Key == Key.F9 && vm.IsOpDoctorPage)
        {
            vm.CallNextPatientCommand.Execute(null);
            e.Handled = true;
        }
    }
}
