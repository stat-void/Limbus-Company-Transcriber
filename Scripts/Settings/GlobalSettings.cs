using Godot;
using System.Linq;
using System.Text.Json;

using Directory = System.IO.Directory;

namespace Void.LC.Tools.Transcriber.Scripts.Settings;

/// <summary>
/// Stored info between sessions
/// </summary>
public static class GlobalSettings
{
    private static GlobalSettingsContainer _currentSettings;

    public static GlobalSettingsContainer GetGlobalSettings()
    {
        if (_currentSettings != null)
            return _currentSettings;
        
        var isExported = !OS.HasFeature("editor");
        var settingsPath = GetSettingsPath(isExported);
        
        if (FileAccess.FileExists(settingsPath))
        {
            var contents = FileAccess.GetFileAsString(settingsPath);
            _currentSettings = JsonSerializer.Deserialize<GlobalSettingsContainer>(contents) ?? new();
        }
        else
        {
            _currentSettings = new();
        }

        return _currentSettings;
    }

    /// <summary>
    /// Check if the given path leads to where Limbus Company is installed at
    /// </summary>
    public static bool VerifyGameLocation(string path)
    {
        var rootLanguages = $"{path}/{_currentSettings.DEFAULT_LANGUAGES_SUFFIX}";
        try
        {
            var hasEN = Directory.EnumerateFiles(rootLanguages + "/en").Any();
            var hasJP = Directory.EnumerateFiles(rootLanguages + "/jp").Any();
            var hasKR = Directory.EnumerateFiles(rootLanguages + "/kr").Any();
            return hasEN && hasJP && hasKR;
        }
        catch (System.IO.DirectoryNotFoundException)
        {
            return false;
        }
    }

    public static void SetFullscreen(bool full)
    {
        var settings = GetGlobalSettings();
        settings.FullScreen = full;
        SaveGlobalSettings();
    }

    public static void SetMultithreaded(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.Multithreaded = choice;
        SaveGlobalSettings();
    }

    public static void SetWritePassives(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.WritePassives = choice;
        SaveGlobalSettings();
    }

    public static void SetWriteSkills(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.WriteSkills = choice;
        SaveGlobalSettings();
    }

    public static void SetWriteKeywordsAndBuffs(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.WriteKeywordsAndBuffs = choice;
        SaveGlobalSettings();
    }

    public static void SetWriteMirrorDungeonGifts(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.WriteMirrorDungeonGifts = choice;
        SaveGlobalSettings();
    }

    public static void SetWriteMirrorDungeonEvents(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.WriteMirrorDungeonEvents = choice;
        SaveGlobalSettings();
    }

    public static void SetWriteStoryAndMisc(bool choice)
    {
        var settings = GetGlobalSettings();
        settings.WriteStoryAndMisc = choice;
        SaveGlobalSettings();
    }


    /// <summary>
    /// Try to save user selected path
    /// </summary>
    /// <returns>
    /// If all default languages with any file data are detected, saves the provided path and returns true. Otherwise false
    /// </returns>
    public static bool TrySetGameLocation(string path)
    {
        var textsFound = VerifyGameLocation(path);
        if (!textsFound)
            return false;

        var settings = GetGlobalSettings();
        if (settings.GameLocation == path)
            return true;

        settings.GameLocation = path;
        SaveGlobalSettings();
        
        return true;
    }

    public static void SetCustomLanguage(string name)
    {
        var settings = GetGlobalSettings();
        settings.CustomLanguageName = name;
        SaveGlobalSettings();
    }

    public static void SetGameLocale(int index)
    {
        var settings = GetGlobalSettings();
        settings.GameLocale = index;
        SaveGlobalSettings();
    }

    /// <summary>
    /// Save any currently changed settings into a json file
    /// </summary>
    private static void SaveGlobalSettings()
    {
        if (_currentSettings == null)
            GetGlobalSettings();
        
        var isExported = !OS.HasFeature("editor");
        var settingsPath = GetSettingsPath(isExported);
        
        var serializedText = JsonSerializer.Serialize(_currentSettings);
        using var file = FileAccess.Open(settingsPath, FileAccess.ModeFlags.Write);
        file.StoreString(serializedText);
        file.Close();
    }


    private static string GetSettingsPath(bool isExported)
    {
        if (isExported)
        {
            var basePath = System.IO.Directory.GetParent(OS.GetExecutablePath());
            return System.IO.Path.Combine(basePath.ToString(), "settings.json");
        }
        else
            return "res://Assets/Settings/settings.json";
    }

}