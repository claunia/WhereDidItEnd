using MsBox.Avalonia;
using MsBox.Avalonia.Base;
using MsBox.Avalonia.Enums;

namespace WhereDidItEnd.Services;

public static class DialogService
{
    public static async Task<ButtonResult> ShowYesNoCancelAsync(string title, string message)
    {
        IMsBox<ButtonResult> box =
            MessageBoxManager.GetMessageBoxStandard(title, message, ButtonEnum.YesNoCancel, Icon.Question);

        return await box.ShowAsync();
    }

    public static async Task<bool> ShowYesNoAsync(string title, string message)
    {
        IMsBox<ButtonResult> box =
            MessageBoxManager.GetMessageBoxStandard(title, message, ButtonEnum.YesNo, Icon.Question);

        ButtonResult result = await box.ShowAsync();

        return result == ButtonResult.Yes;
    }

    public static async Task ShowErrorAsync(string title, string message)
    {
        IMsBox<ButtonResult> box = MessageBoxManager.GetMessageBoxStandard(title, message, ButtonEnum.Ok, Icon.Error);
        await box.ShowAsync();
    }
}
