using Avalonia.Controls;
using WhereDidItEnd.ViewModels;

namespace WhereDidItEnd.Views;

public partial class ScanDialog : Window
{
    public ScanDialog()
    {
        InitializeComponent();
        if(DataContext is ScanDialogViewModel vm) vm.RequestClose = Close;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if(DataContext is ScanDialogViewModel vm) vm.RequestClose = Close;
    }
}