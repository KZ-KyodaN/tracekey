using TraceKey.Core.Dictionary;
using TraceKey.Core.Layouts;
using TraceKey.Core.Models;
using TraceKey.Core.Settings;

namespace TraceKey.Tests;

public class StorageTests : IDisposable
{
    private readonly string _tempDir;

    public StorageTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tracekey_store_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void SettingsManager_SavesAndReloadsSettings()
    {
        string path = Path.Combine(_tempDir, "settings.json");
        var mgr = new SettingsManager(path);
        mgr.Current.ActivationMode = ActivationMode.Hybrid;
        mgr.Current.OverlayOpacity = 0.72;
        mgr.Current.ActiveLayoutId = "jcuken-ru";
        mgr.Save();

        var reloaded = new SettingsManager(path);
        Assert.Equal(ActivationMode.Hybrid, reloaded.Current.ActivationMode);
        Assert.Equal(0.72, reloaded.Current.OverlayOpacity, precision: 2);
        Assert.Equal("jcuken-ru", reloaded.Current.ActiveLayoutId);
    }

    [Fact]
    public void LayoutManager_SavesAndDeletesCustomLayout()
    {
        string dir = Path.Combine(_tempDir, "layouts");
        var mgr = new LayoutManager(dir);
        Assert.Contains(mgr.Layouts, l => l.Id == "qwerty-en");
        Assert.Contains(mgr.Layouts, l => l.Id == "jcuken-ru");

        var custom = mgr.GetLayout("qwerty-en").Clone("my-custom", "My Custom");
        mgr.SaveLayout(custom);

        var reloaded = new LayoutManager(dir);
        Assert.Contains(reloaded.Layouts, l => l.Id == "my-custom");

        Assert.True(reloaded.DeleteCustomLayout("my-custom"));
        Assert.DoesNotContain(reloaded.Layouts, l => l.Id == "my-custom");
    }

    [Fact]
    public void DictionaryService_AddsCustomWordAndRecordsHistory()
    {
        string dbPath = Path.Combine(_tempDir, "dict.db");
        var dict = new SqliteDictionaryService(dbPath);
        dict.AddCustomWord("tracekey", "en");
        dict.RecordWordUsage("tracekey", "en", "TRACEKEY");

        var words = dict.GetWords("en");
        Assert.Contains(words, w => w.Word == "tracekey" && w.IsCustom);

        var history = dict.GetHistory(10);
        Assert.Single(history);
        Assert.Equal("tracekey", history[0].Word);
    }
}
