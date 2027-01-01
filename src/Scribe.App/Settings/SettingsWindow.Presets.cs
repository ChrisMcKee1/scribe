using System.Windows;
using System.Windows.Controls;
using Scribe.Core.Settings;

namespace Scribe.App.Settings;

public partial class SettingsWindow
{
    private void LoadDurationChoices(ComboBox combo, Wpf.Ui.Controls.NumberBox customBox, DurationChoiceKind kind, int value)
    {
        var set = DurationChoices.Build(kind, value);
        combo.ItemsSource = set.Choices;
        combo.SelectedItem = set.Choices.First(choice => choice.IsSelected);
        customBox.Value = value;
        UpdateDurationCustomVisibility(combo, customBox);
    }

    private void DurationCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateDurationCustomVisibility(HistoryRetentionCombo, HistoryRetentionCustomBox);
        UpdateDurationCustomVisibility(MaxDictationCombo, MaxDictationCustomBox);
        UpdateDurationCustomVisibility(IdleReleaseCombo, IdleReleaseCustomBox);
        RefreshHistorySettingsSummary();
    }

    private static void UpdateDurationCustomVisibility(ComboBox combo, Wpf.Ui.Controls.NumberBox customBox)
    {
        customBox.Visibility = combo.SelectedItem is DurationChoice { IsCustom: true }
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // Only called after ValidateDurationChoices passed, so a custom selection holds a whole number in range here.
    private static int SelectedDurationValue(ComboBox combo, Wpf.Ui.Controls.NumberBox customBox, int fallback)
    {
        if (combo.SelectedItem is not DurationChoice choice)
        {
            return fallback;
        }

        if (!choice.IsCustom)
        {
            return choice.Value ?? fallback;
        }

        return customBox.Value is double value ? (int)Math.Round(value) : fallback;
    }
}