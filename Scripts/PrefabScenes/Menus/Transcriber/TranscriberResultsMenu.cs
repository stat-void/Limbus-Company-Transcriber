using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Void.LC.Tools.Transcriber.Scripts.JSON;
using Void.LC.Tools.Transcriber.Scripts.Settings;

using FileAccess = Godot.FileAccess;

namespace Void.LC.Tools.Transcriber.Scripts.PrefabScenes.Menus.Transcriber;

public partial class TranscriberResultsMenu : Control
{
    [Export] protected RichTextLabel CLangText;
    [Export] protected RichTextLabel CLangResultText;
    [Export] protected RichTextLabel LMemResultText;

    [Export] protected CheckBox WPassives;
    [Export] protected CheckBox WSkills;
    [Export] protected CheckBox WKeyBuffs;
    [Export] protected CheckBox WMDEGO;
    [Export] protected CheckBox WMDEvent;
    [Export] protected CheckBox WStoryMisc;

    [Export] protected Button WriteToCustomLanguageButton;
    [Export] protected Button StoreToLocalMemoryButton;
    [Export] protected ProgressBar CLangProgress;
    [Export] protected ProgressBar LMemProgress;

    [Export] protected TabContainer FileChangeTabs;
    [Export] protected VBoxContainer AddedFileContainer;
    [Export] protected VBoxContainer RemovedFileContainer;
    [Export] protected VBoxContainer ModifiedFileContainer;

    private string[] _addedFiles = [];
    private string[] _removedFiles = [];
    private List<FileArrayChanges> _modifiedFiles = [];

    private readonly Color _selectedColor = new("#edcda4");
    private readonly Color _unselectedColor = new("#aa8148");

    private const string CLANG_DEFAULT_TEXT = "Each setting is both Players and Enemies\nWill write over any existing text!";
    private const string CLANG_ERROR_TEXT = "Check or create\n a valid custom language first!";
    private const string CLANG_RESULT_TEXT = "Custom Language Write Finished";
    private const string LMEM_RESULT_TEXT = " Local Memory Write Finished";

    private const string TAB_NEW_FILES = "New Files";
    private const string TAB_REMOVED_FILES = "Removed Files";
    private const string TAB_MODIFIED_FILES = "Modified Files";
    private const string TAB_NO_CHANGES = "No Changes Found";

    public override void _Ready()
    {
        Visible = false;
        CheckGlobalSettings();
        BindEvents();

        WriteToCustomLanguageButton.Visible = true;
        StoreToLocalMemoryButton.Visible = true;
        CLangProgress.Visible = false;
        LMemProgress.Visible = false;
    }

    private void BindEvents()
    {
        WriteToCustomLanguageButton.Pressed += UserClickedCLangButton;
        StoreToLocalMemoryButton.Pressed += UserClickedLMemButton;
        WPassives.Pressed += UserClickedPassive;
        WSkills.Pressed += UserClickedSkill;
        WKeyBuffs.Pressed += UserClickedKeyBuff;
        WMDEGO.Pressed += UserClickedMDEgo;
        WMDEvent.Pressed += UserClickedMDEvent;
        WStoryMisc.Pressed += UserClickedStory;
        TranscriberEvents.OnTranscriberProgressStarted += ProgressStarted;
        TranscriberEvents.OnTranscriberProgressEnded += ProgressEnded;

    }

    private void CheckGlobalSettings()
    {
        var settings = GlobalSettings.GetGlobalSettings();
        WPassives.ButtonPressed = settings.WritePassives;
        WSkills.ButtonPressed = settings.WriteSkills;
        WKeyBuffs.ButtonPressed = settings.WriteKeywordsAndBuffs;
        WMDEGO.ButtonPressed = settings.WriteMirrorDungeonGifts;
        WMDEvent.ButtonPressed = settings.WriteMirrorDungeonEvents;
        WStoryMisc.ButtonPressed = settings.WriteStoryAndMisc;
    }

    // If the language has been changed, then any currently scanned results would be void, otherwise you start searching
    // from the wrong folders for game files on custom file or local storage writing
    public void HideResults()
    {
        Visible = false;
    }


    public void OpenResults(string[] addedFiles, string[] removedFiles, List<FileArrayChanges> modifiedFiles)
    {
        Visible = true;
        CLangResultText.Text = " ";
        LMemResultText.Text = " ";

        _addedFiles = addedFiles ?? [];
        _removedFiles = removedFiles ?? [];
        _modifiedFiles = modifiedFiles ?? [];

        //TODO: In the future, consider a recycler view for better performance. I need to search up how to make it
        // It's not because of performance issues when scrolling, but rather spending less time making new labels
        // Alternatively, a single label and keep pointers on which row region represents which file
        for (int i = AddedFileContainer.GetChildCount()-1; i >= 0; i--)
            AddedFileContainer.GetChild(i).Free();
        for (int i = RemovedFileContainer.GetChildCount()-1; i >= 0; i--)
            RemovedFileContainer.GetChild(i).Free();
        for (int i = ModifiedFileContainer.GetChildCount()-1; i >= 0; i--)
            ModifiedFileContainer.GetChild(i).Free();

        foreach (var file in addedFiles)
        {
            var label = MakeNewRichTextLabel(file);
            AddedFileContainer.AddChild(label);
        }

        foreach (var file in removedFiles)
        {
            var label = MakeNewRichTextLabel(file);
            RemovedFileContainer.AddChild(label);
        }
        foreach (var fArrayChange in modifiedFiles)
        {
            var sb = new StringBuilder();
            sb.Append($"{fArrayChange.File}:\n");
            sb.Append(string.Join("\n", fArrayChange.Changes.Select(f => f.ToString())));
            sb.Append("\n ");
            var text = sb.ToString();
            var label = MakeNewRichTextLabel(text);
            ModifiedFileContainer.AddChild(label);
            
            sb.Clear();
        }
        FileChangeTabs.SetTabHidden(0, _addedFiles.Length == 0);
        FileChangeTabs.SetTabHidden(1, _removedFiles.Length == 0);
        FileChangeTabs.SetTabHidden(2, _modifiedFiles.Count == 0);
        FileChangeTabs.SetTabHidden(3, _addedFiles.Length > 0 || _removedFiles.Length > 0 || _modifiedFiles.Count > 0);

        // Call checkbox method to update what color each entry should have, and the counters for selected files
        RefreshSelectedFiles();
    }

    // --------------------- //
    // --------------------- //
    //   User interactions   //
    // --------------------- //
    // --------------------- //

    private async void UserClickedCLangButton()
    {
        CLangResultText.Text = " ";
        LMemResultText.Text = " ";
        WriteToCustomLanguageButton.Visible = false;
        CLangProgress.Visible = true;
        TranscriberEvents.NotifyProgressStarted();

        var settings = GlobalSettings.GetGlobalSettings();
        var cLang = settings.CustomLanguageName;

        if (string.IsNullOrWhiteSpace(cLang))
        {
            CLangText.Text = CLANG_ERROR_TEXT;
            return;
        }

        var cLangPath = $"{settings.GameLocation}/{settings.CUSTOM_LANGUAGES_SUFFIX}/{cLang}";

        if (!DirAccess.DirExistsAbsolute(cLangPath))
        {
            CLangText.Text = CLANG_ERROR_TEXT;
            return;
        }

        // Since these windows are not visible by default, we can already assume that the private file fields already have data
        CLangText.Text = CLANG_DEFAULT_TEXT;

        var locale = settings.GameLocaleAsString;
        var gamePath = $"{settings.GameLocation}/{settings.DEFAULT_LANGUAGES_SUFFIX}/{locale}";

        var filesDone = 0;
        var fileCount = _addedFiles.Length + _removedFiles.Length + _modifiedFiles.Count;

        await Parallel.ForEachAsync(_addedFiles, async (file, _) =>
        {
            if (IsFileIncludedToCustomLanguage(file))
            {
                var fullCustomFilePath = GenerateFoldersAndGetCustomFilePath(cLangPath, file);
                var sourceBytes = File.ReadAllBytes($"{gamePath}/{file}");
                File.WriteAllBytes(fullCustomFilePath, sourceBytes);
            }
            
            filesDone++;
            Callable.From(() => { CLangProgress.Value = (double) filesDone / fileCount * 100; }).CallDeferred();
        });

        await Parallel.ForEachAsync(_removedFiles, async (file, _) =>
        {
            if (IsFileIncludedToCustomLanguage(file))
            {
                var fullCustomFilePath = GenerateFoldersAndGetCustomFilePath(cLangPath, file);
                File.Delete(fullCustomFilePath);
            }
            
            filesDone++;
            Callable.From(() => { CLangProgress.Value = (double) filesDone / fileCount * 100; }).CallDeferred();
        });

        await Parallel.ForEachAsync(_modifiedFiles, async (diff, _) =>
        {
            if (IsFileIncludedToCustomLanguage(diff.File))
            {
                var fullCustomFilePath = GenerateFoldersAndGetCustomFilePath(cLangPath, diff.File);

                // If file does not exist, write the entire file from source to this path
                if (!FileAccess.FileExists(fullCustomFilePath))
                {
                    var sourceBytes = File.ReadAllBytes($"{gamePath}/{diff.File}");
                    File.WriteAllBytes(fullCustomFilePath, sourceBytes);
                }

                // If it does exist, then parse it with the json read system and modify it based on the changes
                else
                {
                    var cFileBytes = File.ReadAllBytes(fullCustomFilePath);
                    var cFileParsed = FileArray.Parse(cFileBytes);
                    var cModResult = JSONArrayDiff.Apply(cFileParsed, diff);
                    File.WriteAllBytes(fullCustomFilePath, cModResult);
                }
            }

            filesDone++;
            Callable.From(() => { CLangProgress.Value = (double) filesDone / fileCount * 100; }).CallDeferred();
        });

        WriteToCustomLanguageButton.Visible = true;
        CLangProgress.Visible = false;
        TranscriberEvents.NotifyProgressEnded();

        CLangResultText.Text = CLANG_RESULT_TEXT;
    }

    private async void UserClickedLMemButton()
    {
        CLangResultText.Text = " ";
        LMemResultText.Text = " ";
        StoreToLocalMemoryButton.Visible = false;
        LMemProgress.Visible = true;
        TranscriberEvents.NotifyProgressStarted();

        var isExported = !OS.HasFeature("editor");
        var settings = GlobalSettings.GetGlobalSettings();
        var locale = settings.GameLocaleAsString;
        var gamePath = $"{settings.GameLocation}/{settings.DEFAULT_LANGUAGES_SUFFIX}/{locale}";
        var targetMemoryPath = settings.GetStoragePath(isExported);

        var filesDone = 0;
        var fileCount = _addedFiles.Length + _removedFiles.Length + _modifiedFiles.Count;
        
        await Parallel.ForEachAsync(_addedFiles, async (file, _) =>
        {
            // Depending on export mode, read the lines one by one, replacing their line breaks
            var sourcePath = Path.Combine(gamePath, file);
            var sourceText = File.ReadAllText(sourcePath);
            if (!isExported)
                sourceText = sourceText.Replace("\r\n", "\n").Replace("\r", "\n");

            var fullLocalPath = GenerateFoldersForLocalFilePath(targetMemoryPath, file);
            File.WriteAllText(fullLocalPath, sourceText);

            filesDone += 1;
            Callable.From(() => { LMemProgress.Value = (double) filesDone / fileCount * 100; }).CallDeferred();
        });

        await Parallel.ForEachAsync(_removedFiles, async (file, _) =>
        {
            var fullLocalPath = GenerateFoldersForLocalFilePath(targetMemoryPath, file);
            File.Delete(fullLocalPath);

            filesDone += 1;
            Callable.From(() => { LMemProgress.Value = (double) filesDone / fileCount * 100; }).CallDeferred();
        });

        await Parallel.ForEachAsync(_modifiedFiles, async (diff, _) => 
        {
            var fullLocalPath = GenerateFoldersForLocalFilePath(targetMemoryPath, diff.File);

            // If file does not exist, write the entire file from source to this path
            // This probably shouldn't ever happen
            if (!FileAccess.FileExists(fullLocalPath))
            {
                var sourcePath = Path.Combine(gamePath, diff.File);
                var sourceText = File.ReadAllText(sourcePath);
                if (!isExported)
                    sourceText = sourceText.Replace("\r\n", "\n").Replace("\r", "\n");

                File.WriteAllText(fullLocalPath, sourceText);
            }

            // If it does exist, then parse it with the json read system and modify it based on the changes
            else
            {
                var tFileBytes = File.ReadAllBytes(fullLocalPath);
                var tFileParsed = FileArray.Parse(tFileBytes);
                var tModResult = JSONArrayDiff.Apply(tFileParsed, diff, "\n");

                JSONArrayDiff.Report("after apply", Path.Combine(gamePath, diff.File), tModResult);

                File.WriteAllBytes(fullLocalPath, tModResult);

                JSONArrayDiff.Report("after write", Path.Combine(gamePath, diff.File), File.ReadAllBytes(fullLocalPath));
            }

            filesDone += 1;
            Callable.From(() => { LMemProgress.Value = (double) filesDone / fileCount * 100; }).CallDeferred();
        });

        // Build log file
        var log = new StringBuilder();
        if (_addedFiles.Length > 0)
        {
            log.AppendLine($"Added [{_addedFiles.Length}] files:");
            foreach (var file in _addedFiles)
                log.AppendLine($"* {file}");
        }

        if (_removedFiles.Length > 0)
        {
            var logRemovedExtraLineBreak = _addedFiles.Length > 0 ? "\n" : "";
            log.AppendLine($"{logRemovedExtraLineBreak}Removed [{_removedFiles.Length}] files:");
            foreach (var file in _removedFiles)
                log.AppendLine($"* {file}");
        }

        if (_modifiedFiles.Count > 0)
        {
            var logModifiedExtraLineBreak = _addedFiles.Length > 0 || _removedFiles.Length > 0 ? "\n" : "";
            log.AppendLine($"{logModifiedExtraLineBreak}Modified [{_modifiedFiles.Count}] files:");
            foreach (var diff in _modifiedFiles)
                log.AppendLine($"* {diff.File}:\n{string.Join("\n", diff.Changes)}");
        }

        if (log.Length > 0)
        {
            var logFileName = $"LCT-{DateTime.UtcNow.ToString("yyyy-MM-dd-HH-mm-ss")}.txt";
            var logPath = Path.Combine(settings.GetLogsPath(isExported), logFileName);
            File.WriteAllText(logPath, log.ToString());
        }

        StoreToLocalMemoryButton.Visible = true;
        LMemProgress.Visible = false;
        TranscriberEvents.NotifyProgressEnded();

        LMemResultText.Text = LMEM_RESULT_TEXT;
    }

    private void UserClickedPassive()
    {
        GlobalSettings.SetWritePassives(WPassives.ButtonPressed);
        RefreshSelectedFiles();
    }

    private void UserClickedSkill()
    {
        GlobalSettings.SetWriteSkills(WSkills.ButtonPressed);
        RefreshSelectedFiles();
    }

    private void UserClickedKeyBuff()
    {
        GlobalSettings.SetWriteKeywordsAndBuffs(WKeyBuffs.ButtonPressed);
        RefreshSelectedFiles();
    }

    private void UserClickedMDEgo()
    {
        GlobalSettings.SetWriteMirrorDungeonGifts(WMDEGO.ButtonPressed);
        RefreshSelectedFiles();
    }

    private void UserClickedMDEvent()
    {
        GlobalSettings.SetWriteMirrorDungeonEvents(WMDEvent.ButtonPressed);
        RefreshSelectedFiles();
    }

    private void UserClickedStory()
    {
        GlobalSettings.SetWriteStoryAndMisc(WStoryMisc.ButtonPressed);
        RefreshSelectedFiles();
    }

    // -------------------- //
    // -------------------- //
    //   Helper functions   //
    // -------------------- //
    // -------------------- //

    private void RefreshSelectedFiles()
    {
        var validAdditions = 0;
        var validRemovals = 0;
        var validModifics = 0;


        for (int i = 0; i < _addedFiles.Length; i++)
        {
            var included = IsFileIncludedToCustomLanguage(_addedFiles[i]);
            ReprocessFileChosen(AddedFileContainer, i, included);
            if (included)
                validAdditions++;
        }

        for (int i = 0; i < _removedFiles.Length; i++)
        {
            var included = IsFileIncludedToCustomLanguage(_removedFiles[i]);
            ReprocessFileChosen(RemovedFileContainer, i, included);
            if (included)
                validRemovals++;
        }

        for (int i = 0; i < _modifiedFiles.Count; i++)
        {
            var included = IsFileIncludedToCustomLanguage(_modifiedFiles[i].File);
            ReprocessFileChosen(ModifiedFileContainer, i, included);
            if (included)
                validModifics++;
        }

        FileChangeTabs.SetTabTitle(0, $"{TAB_NEW_FILES} ({validAdditions}/{_addedFiles.Length})");
        FileChangeTabs.SetTabTitle(1, $"{TAB_REMOVED_FILES} ({validRemovals}/{_removedFiles.Length})");
        FileChangeTabs.SetTabTitle(2, $"{TAB_MODIFIED_FILES} ({validModifics}/{_modifiedFiles.Count})");
    }
    
    private void ReprocessFileChosen(VBoxContainer parent, int index, bool included)
    {
        var color = included ? _selectedColor : _unselectedColor;
        (parent.GetChild(index) as RichTextLabel)?.AddThemeColorOverride("default_color", color);
    }

    private bool IsFileIncludedToCustomLanguage(string filePath)
    {
        var allowPassive = filePath.Contains("Passive") || filePath.Contains("PanicInfo");
        var allowSkill = filePath.Contains("Skills") || filePath.Contains("_Egos");
        var allowKeyBuf = filePath.Contains("Bufs") || filePath.Contains("BattleKeywords") || filePath.Contains("UnitKeyword")  || filePath.Contains("SynergyKeyword");
        var allowEgoGift = filePath.Contains("egogift", StringComparison.CurrentCultureIgnoreCase);
        var allowEvent = filePath.Contains("ActionEvents") || filePath.Contains("AbEvents");

        var isPassive   = WPassives.ButtonPressed   && allowPassive;
        var isSkill     = WSkills.ButtonPressed     && allowSkill;
        var isKeyOrBuf  = WKeyBuffs.ButtonPressed   && allowKeyBuf;
        var isEGOGift   = WMDEGO.ButtonPressed      && allowEgoGift;
        var isEvent     = WMDEvent.ButtonPressed    && allowEvent;
        var isStoryOrAnythingElse = WStoryMisc.ButtonPressed && !allowPassive && !allowSkill && !allowKeyBuf && !allowEgoGift && !allowEvent;

        return isPassive || isSkill || isKeyOrBuf || isEGOGift || isEvent || isStoryOrAnythingElse;
    }

    private void ProgressStarted()
        => SetButtonsDisabled(true);

    private void ProgressEnded()
        => SetButtonsDisabled(false);

    private void SetButtonsDisabled(bool disabled)
    {
        WPassives.Disabled = disabled;
        WSkills.Disabled = disabled;
        WKeyBuffs.Disabled = disabled;
        WMDEGO.Disabled = disabled;
        WMDEvent.Disabled = disabled;
        WStoryMisc.Disabled = disabled;
        WriteToCustomLanguageButton.Disabled = disabled;
        StoreToLocalMemoryButton.Disabled = disabled;
    }

    private static RichTextLabel MakeNewRichTextLabel(string text)
        => new()
        {
            Text = text,
            FitContent = true,
            MouseFilter = MouseFilterEnum.Pass
        };

    private static string GenerateFoldersAndGetCustomFilePath(string cLangPath, string localFilePath)
    {
        // Create folders if needed
        string[] split = localFilePath.Split(['/', '\\']);
        for (int i = 0; i < split.Length-1; i++)
        {
            var folder = Path.Combine(cLangPath, Path.Combine(split[0..(i + 1)]));
            DirAccess.MakeDirAbsolute(folder);
        }

        // Take away the locale from the file name, then combine the whole array into one whole path
        // Regardless of if the file exists or not, completely replace with the addition
        split[^1] = split[^1][3..];
        return Path.Combine(cLangPath, Path.Combine(split));
    }

    private static string GenerateFoldersForLocalFilePath(string targetMemoryPath, string localFilePath)
    {
        // Create folders if needed
        string[] split = localFilePath.Split(['/', '\\']);
        for (int i = 0; i < split.Length-1; i++)
        {
            var folder = Path.Combine(targetMemoryPath, Path.Combine(split[0..(i + 1)]));
            DirAccess.MakeDirAbsolute(folder);
        }

        return Path.Combine(targetMemoryPath, localFilePath);
    }

}
