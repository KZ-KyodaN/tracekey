using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using TraceKey.App.Services;
using TraceKey.App.Views;

namespace TraceKey.App;

public partial class MainWindow : Window
{
    private readonly AppCoordinator _coordinator;
    private readonly DashboardView _dashboardView;
    private readonly KeyboardEditorView _editorView;
    private readonly AppearanceView _appearanceView;
    private readonly GesturesView _gesturesView;
    private readonly DictionaryView _dictionaryView;
    private readonly ShortcutsView _shortcutsView;
    private readonly GeneralView _generalView;

    public bool AllowRealClose { get; set; }

    public MainWindow(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;

        _dashboardView = new DashboardView(coordinator);
        _editorView = new KeyboardEditorView(coordinator);
        _appearanceView = new AppearanceView(coordinator);
        _gesturesView = new GesturesView(coordinator);
        _dictionaryView = new DictionaryView(coordinator);
        _shortcutsView = new ShortcutsView(coordinator);
        _generalView = new GeneralView(coordinator);

        ContentHost.Content = _dashboardView;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowRealClose && _coordinator.Settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (ContentHost is null || sender is not System.Windows.Controls.RadioButton rb || rb.Tag is not string tag)
            return;

        switch (tag)
        {
            case "Dashboard":
                _dashboardView.Refresh();
                ContentHost.Content = _dashboardView;
                break;
            case "Editor":
                _editorView.Refresh();
                ContentHost.Content = _editorView;
                break;
            case "Appearance":
                _appearanceView.Refresh();
                ContentHost.Content = _appearanceView;
                break;
            case "Gestures":
                _gesturesView.Refresh();
                ContentHost.Content = _gesturesView;
                break;
            case "Dictionary":
                _dictionaryView.Refresh();
                ContentHost.Content = _dictionaryView;
                break;
            case "Shortcuts":
                _shortcutsView.Refresh();
                ContentHost.Content = _shortcutsView;
                break;
            case "General":
                _generalView.Refresh();
                ContentHost.Content = _generalView;
                break;
        }
    }
}
