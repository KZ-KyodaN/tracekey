using System.Windows;
using System.Windows.Controls;
using TraceKey.App.Services;
using TraceKey.Core.Models;

namespace TraceKey.App.Views;

public partial class GesturesView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private bool _loading;

    public GesturesView(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;
        Refresh();
    }

    public void Refresh()
    {
        _loading = true;
        try
        {
            var s = _coordinator.Settings;
            AlgoCombo.SelectedIndex = (int)s.Algorithm;
            JitterSlider.Value = s.JitterFilterPx;
            JitterText.Text = $"{s.JitterFilterPx:0.0} px";
            AutoCorrectCheck.IsChecked = s.EnableAutoCorrect;
            TrailingSpaceCheck.IsChecked = s.AppendTrailingSpace;
            CapitalizeCheck.IsChecked = s.AutoCapitalizeSentence;
        }
        finally
        {
            _loading = false;
        }
    }

    private void Save()
    {
        if (_loading || !IsLoaded || _coordinator is null) return;
        var s = _coordinator.Settings;
        s.Algorithm = (RecognitionAlgorithm)Math.Max(0, AlgoCombo.SelectedIndex);
        s.JitterFilterPx = Math.Round(JitterSlider.Value, 1);
        JitterText.Text = $"{s.JitterFilterPx:0.0} px";
        s.EnableAutoCorrect = AutoCorrectCheck.IsChecked == true;
        s.AppendTrailingSpace = TrailingSpaceCheck.IsChecked == true;
        s.AutoCapitalizeSentence = CapitalizeCheck.IsChecked == true;

        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
    }

    private void AlgoCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => Save();
    private void JitterSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Save();
    private void Check_Changed(object sender, RoutedEventArgs e) => Save();
}
