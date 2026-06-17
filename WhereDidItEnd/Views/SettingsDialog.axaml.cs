using Avalonia.Controls;
using WhereDidItEnd.ViewModels;

namespace WhereDidItEnd.Views;

public partial class SettingsDialog : Window
{
    public SettingsDialog()
    {
        InitializeComponent();
        HookClose();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        HookClose();
    }

    private void HookClose()
    {
        if(DataContext is SettingsDialogViewModel vm) vm.RequestClose = result => Close(result);
    }
}
