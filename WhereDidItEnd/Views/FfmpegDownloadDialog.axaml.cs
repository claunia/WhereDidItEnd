using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace WhereDidItEnd.Views;

public partial class FfmpegDownloadDialog : Window
{
    public bool AllowClose { get; set; }

    public FfmpegDownloadDialog()
    {
        InitializeComponent();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if(!AllowClose) e.Cancel = true;

        base.OnClosing(e);
    }
}
