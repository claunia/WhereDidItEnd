using Avalonia.Controls;
using WhereDidItEnd.ViewModels;

namespace WhereDidItEnd.Views;

public partial class SearchDialog : Window
{
    public SearchDialog()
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
        if(DataContext is SearchDialogViewModel vm) vm.RequestClose = Close;
    }
}
