using Avalonia.Controls;
using WhereDidItEnd.ViewModels;

namespace WhereDidItEnd.Views;

public partial class VolumePropertiesDialog : Window
{
    public VolumePropertiesDialog()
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
        if(DataContext is VolumePropertiesDialogViewModel vm) vm.RequestClose = Close;
    }
}
