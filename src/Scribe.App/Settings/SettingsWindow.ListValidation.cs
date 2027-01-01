using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Scribe.Core.Models;
using Scribe.Core.Settings;

namespace Scribe.App.Settings;

public partial class SettingsWindow
{

    private void ShowValidation(FrameworkElement panel, TextBlock text, Wpf.Ui.Controls.SymbolIcon icon, Control field, string message)
    {
        text.Text = message;
        icon.SetResourceReference(ForegroundProperty, "SystemFillColorCriticalBrush");
        panel.Visibility = Visibility.Visible;
        AutomationProperties.SetHelpText(field, message);
        if (field.IsKeyboardFocusWithin)
        {
            AnnounceFrom(field, message);
        }
    }

    private static void HideValidation(FrameworkElement panel, TextBlock text, Control field)
    {
        text.Text = string.Empty;
        panel.Visibility = Visibility.Collapsed;
        AutomationProperties.SetHelpText(field, string.Empty);
    }

    private void RefreshTextChangesNotice()
    {
        var state = TextChangesNotice.Describe(PostCheck?.IsChecked == true, AiCleanupCheck?.IsChecked == true);
        if (DictionaryTextChangesNotice is not null)
        {
            DictionaryTextChangesNotice.Visibility = state.Show ? Visibility.Visible : Visibility.Collapsed;
            DictionaryTextChangesInfoBar.Message = state.Message;
            DictionaryTextChangesActionButton.Content = state.ActionText;
        }

        if (SnippetTextChangesNotice is not null)
        {
            SnippetTextChangesNotice.Visibility = state.Show ? Visibility.Visible : Visibility.Collapsed;
            SnippetTextChangesInfoBar.Message = state.Message;
            SnippetTextChangesActionButton.Content = state.ActionText;
        }
    }

    private void TextChangesNoticeButton_Click(object sender, RoutedEventArgs e)
    {
        PostCheck.IsChecked = true;
        RefreshTextChangesNotice();
        UpdateDictionaryGlossaryHint();
    }
}
