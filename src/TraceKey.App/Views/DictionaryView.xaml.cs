using System.Windows;
using System.Windows.Controls;
using TraceKey.App.Services;

namespace TraceKey.App.Views;

public partial class DictionaryView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private string _currentLang = "en";

    public DictionaryView(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;
        LangCombo.SelectedIndex = 0;
        Refresh();
    }

    public void Refresh()
    {
        var words = _coordinator.Dictionary.GetWords(_currentLang);
        string filter = SearchBox.Text.Trim();
        if (!string.IsNullOrEmpty(filter))
            words = words.Where(w => w.Word.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();

        WordsListBox.ItemsSource = words.Take(200)
            .Select(w => $"{w.Word}  (freq: {w.Frequency}){(w.IsCustom ? "  [custom]" : "")}")
            .ToList();

        HistoryListBox.ItemsSource = _coordinator.Dictionary.GetHistory(50)
            .Select(h => $"{h.Word}  [{h.LanguageCode}]  <- {h.RawSequence}")
            .ToList();
    }

    private void LangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LangCombo.SelectedItem is ComboBoxItem item && item.Tag is string lang)
        {
            _currentLang = lang;
            Refresh();
        }
    }

    private void AddWord_Click(object sender, RoutedEventArgs e)
    {
        string word = NewWordBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(word)) return;
        _coordinator.Dictionary.AddCustomWord(word, _currentLang);
        NewWordBox.Clear();
        Refresh();
    }

    private void RemoveWord_Click(object sender, RoutedEventArgs e)
    {
        if (WordsListBox.SelectedItem is not string line) return;
        string word = line.Split(' ')[0];
        _coordinator.Dictionary.RemoveCustomWord(word, _currentLang);
        Refresh();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    private void ClearHistory_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.Dictionary.ClearHistory();
        Refresh();
    }
}
