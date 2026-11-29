using System.IO;
using Godot;

namespace Void.LC.Tools.Transcriber.Scripts.Settings;

/// <summary>
/// Container class for preserving generic settings
/// </summary>
public class GlobalSettingsContainer
{
    public readonly string ANDROID_PATH = "Internal storage/Android/data/com.ProjectMoon.LimbusCompany/files";
    public readonly string DEFAULT_LANGUAGES_SUFFIX = "LimbusCompany_Data/Assets/Resources_moved/Localize";
    public readonly string CUSTOM_LANGUAGES_SUFFIX = "LimbusCompany_Data/Lang";
    
    /// <summary>
    /// Should the app be displayed on the entire screen?
    /// </summary>
    public bool FullScreen { get; set; } = false;

    /// <summary>
    /// Should the file scanning process be done on separate threads to possibly speed it up?
    /// </summary>
    public bool Multithreaded { get; set; } = false;

    /// <summary>
    /// Should Passive files get written into the custom language?
    /// </summary>
    public bool WritePassives { get; set; } = false;

    /// <summary>
    /// Should Player and Enemy Skill files get written into the custom language?
    /// </summary>
    public bool WriteSkills { get; set; } = false;

    /// <summary>
    /// Should Keyword and Buff files get written into the custom language?
    /// </summary>
    public bool WriteKeywordsAndBuffs { get; set; } = false;

    /// <summary>
    /// Should Mirror Dungeon E.G.O Gift files get written into the custom language?
    /// </summary>
    public bool WriteMirrorDungeonGifts { get; set; } = false;

    /// <summary>
    /// Should Mirror Dungeon Event files get written into the custom language?
    /// </summary>
    public bool WriteMirrorDungeonEvents { get; set; } = false;

    /// <summary>
    /// Should Story and various UI/Dialogue/Other files get written into the custom language?
    /// </summary>
    public bool WriteStoryAndMisc { get; set; } = false;

    /// <summary>
    /// The file path where Limbus Company is saved on this device
    /// </summary>
    public string GameLocation { get; set; } = "";

    /// <summary>
    /// The name of the language where changes can be written into
    /// </summary>
    public string CustomLanguageName { get; set; } = "";

    /// <summary>
    /// The game language that is currently being read from
    /// </summary>
    /// <remarks>
    /// 0 is 'en', 1 is 'jp', 2 is 'kr'. Any other number is interpreted as 0.
    /// </remarks>
    public int GameLocale { get; set; } = 0;

    /// <summary>
    /// Get the Game Language setting converted as the folder name
    /// </summary>
    public string GameLocaleAsString
        => GameLocale switch
        {
            0 => "en",
            1 => "jp",
            2 => "kr",
            _ => "en"
        };

    public string GetStoragePath(bool isExported)
        => BuildPath(isExported, "LocalFiles", GameLocaleAsString);

    public string GetLogsPath(bool isExported)
        => BuildPath(isExported, "Logs", GameLocaleAsString);

    private static string BuildPath(bool isExported, string folder, string locale)
    {
        // If it's run as an executable, have the folders be next to the executable for users to see
        // When run from the editor, store them locally inside the application, excluding them from git
        string localPath;
        if (isExported)
        {
            var basePath = Directory.GetParent(OS.GetExecutablePath());
            DirAccess.MakeDirAbsolute($"{basePath}/{folder}");
            DirAccess.MakeDirAbsolute($"{basePath}/{folder}/{locale}");
            localPath = $"{basePath}/{folder}/{locale}";
        }
        else
        {
            DirAccess.MakeDirAbsolute($"res://Assets/{folder}");
            DirAccess.MakeDirAbsolute($"res://Assets/{folder}/{locale}");
            localPath = ProjectSettings.GlobalizePath($"res://Assets/{folder}/{locale}");
        }

        return localPath;
    }
}