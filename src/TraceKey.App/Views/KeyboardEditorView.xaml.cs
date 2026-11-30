using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using TraceKey.App.Services;
using TraceKey.Core.Models;

namespace TraceKey.App.Views;

public partial class KeyboardEditorView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private bool _isLoading;
    private KeyDefinition? _selectedKey;

    public KeyboardEditorView(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;

        _coordinator.Overlay.KeySelected += id => Dispatcher.BeginInvoke(() => SelectKeyById(id));
        _coordinator.Overlay.KeyModified += key => Dispatcher.BeginInvoke(() =>
        {
            _coordinator.LayoutManager.SaveLayout(_coordinator.ActiveLayout);
            if (_selectedKey?.Id == key.Id) LoadKeyInspector(key);
        });
        _coordinator.Overlay.EditModeExited += () => Dispatcher.BeginInvoke(Refresh);

        Refresh();
    }

    public void Refresh()
    {
        _isLoading = true;
        try
        {
            LayoutCombo.ItemsSource = _coordinator.LayoutManager.Layouts.ToList();
            LayoutCombo.SelectedValue = _coordinator.Settings.ActiveLayoutId;
            DeleteLayoutBtn.IsEnabled = !_coordinator.ActiveLayout.IsBuiltIn;

            ScaleSlider.Value = _coordinator.Settings.OverlayScale;
            ScaleValueText.Text = $"{_coordinator.Settings.OverlayScale:F2}x";
            EditOverlayBtn.Content = _coordinator.Overlay.IsEditMode ? "Exit Edit Mode" : "Open Overlay Edit Mode";

            RefreshKeysList();
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void RefreshKeysList()
    {
        var layout = _coordinator.ActiveLayout;
        KeysListBox.ItemsSource = layout.Keys
            .Select(k => $"{k.Symbol}  ({k.Id}){(k.IsDuplicate ? " [Dup]" : "")}")
            .ToList();

        if (layout.Keys.Count > 0)
        {
            int idx = _selectedKey is not null ? layout.Keys.FindIndex(k => k.Id == _selectedKey.Id) : 0;
            KeysListBox.SelectedIndex = Math.Max(0, idx);
        }
    }

    private void SelectKeyById(string id)
    {
        var layout = _coordinator.ActiveLayout;
        int idx = layout.Keys.FindIndex(k => k.Id == id);
        if (idx >= 0)
        {
            KeysListBox.SelectedIndex = idx;
            LoadKeyInspector(layout.Keys[idx]);
        }
    }

    private void LoadKeyInspector(KeyDefinition key)
    {
        _selectedKey = key;
        SymbolBox.Text = key.Symbol;
        PosXBox.Text = key.X.ToString("0.##", CultureInfo.InvariantCulture);
        PosYBox.Text = key.Y.ToString("0.##", CultureInfo.InvariantCulture);
        WidthBox.Text = key.Width.ToString("0.##", CultureInfo.InvariantCulture);
        HeightBox.Text = key.Height.ToString("0.##", CultureInfo.InvariantCulture);
        SymOffsetXBox.Text = key.SymbolOffsetX.ToString("0.##", CultureInfo.InvariantCulture);
        SymOffsetYBox.Text = key.SymbolOffsetY.ToString("0.##", CultureInfo.InvariantCulture);
        PriorityBox.Text = key.RecognitionPriority.ToString("0.##", CultureInfo.InvariantCulture);
        KeyColorBox.Text = key.BackgroundColor ?? string.Empty;
    }

    private void EditOverlayBtn_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.SetEditMode(!_coordinator.Overlay.IsEditMode);
        Refresh();
    }

    private void LayoutCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading || LayoutCombo.SelectedValue is not string id) return;
        _coordinator.Settings.ActiveLayoutId = id;
        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
        _selectedKey = null;
        Refresh();
    }

    private void ScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoading || !IsLoaded || _coordinator is null || ScaleValueText is null) return;
        _coordinator.Settings.OverlayScale = Math.Round(e.NewValue, 2);
        ScaleValueText.Text = $"{_coordinator.Settings.OverlayScale:F2}x";
        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
    }

    private void KeysListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        int idx = KeysListBox.SelectedIndex;
        var keys = _coordinator.ActiveLayout.Keys;
        if (idx < 0 || idx >= keys.Count) return;

        var key = keys[idx];
        LoadKeyInspector(key);
        _coordinator.Overlay.SelectedKeyId = key.Id;
    }

    private void ApplyKeyChanges_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedKey is null) return;

        _selectedKey.Symbol = string.IsNullOrWhiteSpace(SymbolBox.Text) ? "?" : SymbolBox.Text.Trim();
        if (double.TryParse(PosXBox.Text, CultureInfo.InvariantCulture, out double x)) _selectedKey.X = Math.Max(0, x);
        if (double.TryParse(PosYBox.Text, CultureInfo.InvariantCulture, out double y)) _selectedKey.Y = Math.Max(0, y);
        if (double.TryParse(WidthBox.Text, CultureInfo.InvariantCulture, out double w)) _selectedKey.Width = Math.Max(20, w);
        if (double.TryParse(HeightBox.Text, CultureInfo.InvariantCulture, out double h)) _selectedKey.Height = Math.Max(20, h);
        if (double.TryParse(SymOffsetXBox.Text, CultureInfo.InvariantCulture, out double ox)) _selectedKey.SymbolOffsetX = ox;
        if (double.TryParse(SymOffsetYBox.Text, CultureInfo.InvariantCulture, out double oy)) _selectedKey.SymbolOffsetY = oy;
        if (double.TryParse(PriorityBox.Text, CultureInfo.InvariantCulture, out double prio)) _selectedKey.RecognitionPriority = Math.Clamp(prio, 0.1, 5.0);
        _selectedKey.BackgroundColor = string.IsNullOrWhiteSpace(KeyColorBox.Text) ? null : KeyColorBox.Text.Trim();

        _coordinator.LayoutManager.SaveLayout(_coordinator.ActiveLayout);
        _coordinator.ApplyAllSettings();
        RefreshKeysList();
    }

    private void AddKey_Click(object sender, RoutedEventArgs e)
    {
        var layout = _coordinator.ActiveLayout;
        var newKey = new KeyDefinition
        {
            Symbol = "A",
            X = 24,
            Y = 24,
            Width = 54,
            Height = 54
        };
        layout.Keys.Add(newKey);
        _coordinator.LayoutManager.SaveLayout(layout);
        _coordinator.ApplyAllSettings();
        _selectedKey = newKey;
        RefreshKeysList();
    }

    private void DuplicateKey_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedKey is null) return;
        var layout = _coordinator.ActiveLayout;
        var dup = _selectedKey.Clone(20, 20, markAsDuplicate: true);
        layout.Keys.Add(dup);
        _coordinator.LayoutManager.SaveLayout(layout);
        _coordinator.ApplyAllSettings();
        _selectedKey = dup;
        RefreshKeysList();
    }

    private void DeleteKey_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedKey is null) return;
        var layout = _coordinator.ActiveLayout;
        layout.Keys.RemoveAll(k => k.Id == _selectedKey.Id);
        _selectedKey = null;
        _coordinator.LayoutManager.SaveLayout(layout);
        _coordinator.ApplyAllSettings();
        RefreshKeysList();
    }

    private void CloneLayout_Click(object sender, RoutedEventArgs e)
    {
        var current = _coordinator.ActiveLayout;
        string id = $"custom-{Guid.NewGuid().ToString("N")[..5]}";
        var clone = current.Clone(id, $"{current.Name} (Custom)");
        _coordinator.LayoutManager.SaveLayout(clone);
        _coordinator.Settings.ActiveLayoutId = clone.Id;
        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
        Refresh();
    }

    private void DeleteLayout_Click(object sender, RoutedEventArgs e)
    {
        var current = _coordinator.ActiveLayout;
        if (current.IsBuiltIn) return;
        if (_coordinator.LayoutManager.DeleteCustomLayout(current.Id))
        {
            _coordinator.Settings.ActiveLayoutId = "qwerty-en";
            _coordinator.SettingsManager.Save();
            _coordinator.ApplyAllSettings();
            Refresh();
        }
    }

    private void ResetLayout_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.LayoutManager.ResetBuiltInLayout(_coordinator.ActiveLayout.Id);
        _coordinator.ApplyAllSettings();
        Refresh();
    }
}
