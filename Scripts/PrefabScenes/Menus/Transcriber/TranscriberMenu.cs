using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Void.LC.Tools.Transcriber.Scripts.JSON;
using Void.LC.Tools.Transcriber.Scripts.Settings;

using FileAccess = Godot.FileAccess;

namespace Void.LC.Tools.Transcriber.Scripts.PrefabScenes.Menus.Transcriber;

public partial class TranscriberMenu : Menu
{
    private const string DEFAULT_CLANG_TEXT = "Custom Language Name";
    private const string CLANG_NOT_FOUND = "Language was not found";
    private const string CLANG_FOUND = "Custom Language Exists";
    private const string CLANG_ALREADY_CREATED = "Language already created";
    private const string CLANG_CREATED = "Custom Language Created";

    [Export] protected TranscriberResultsMenu Results;

    [Export] protected FontFile Title;
    [Export] protected FontFile Context;

    [Export] protected OptionButton LocaleSelectButton;
    [Export] protected CheckBox MultithreadCheckbox;
    [Export] protected Button ScanButton;

    [Export] protected RichTextLabel CLangTitle;
    [Export] protected LineEdit CLangNameInput;
    [Export] protected Button CheckCLangButton;
    [Export] protected Button CreateCLangButton;

    public override void _Ready()
    {
        CheckGlobalSettings();
        BindEvents();
    }

    private void BindEvents()
    {
        ScanButton.Pressed += UserClickedScanButton;
        CheckCLangButton.Pressed += UserClickedCheckButton;
        CreateCLangButton.Pressed += UserClickedCreateButton;
        LocaleSelectButton.ItemSelected += UserChangedGameLocale;
        MultithreadCheckbox.Pressed += UserClickedMultithreaded;
    }

    private void CheckGlobalSettings()
    {
        var settings = GlobalSettings.GetGlobalSettings();
        LocaleSelectButton.Selected = settings.GameLocale;
        MultithreadCheckbox.ButtonPressed = settings.Multithreaded;
        CLangNameInput.Text = settings.CustomLanguageName;
    }

    private async void UserClickedScanButton()
    {
        var isExported = !OS.HasFeature("editor");
        var settings = GlobalSettings.GetGlobalSettings();

        // Note, on Windows, calls to access directories return them with '\' between folders, but apparently it's okay with forward and back slashes getting mixed.
        // I'm not sure how this reacts on Linux though, info says that everything should be '/'
        var gamePath = Path.Combine(settings.GameLocation, settings.DEFAULT_LANGUAGES_SUFFIX, settings.GameLocaleAsString);
        var localPath = settings.GetStoragePath(isExported);

        List<string> localGameFiles = [.. Directory.GetFiles(localPath, "*.json", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(localPath, file))];
        List<string> allGameFiles = [.. Directory.GetFiles(gamePath, "*.json", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(gamePath, file))];
        
        //TODO: This document has an issue with having multiple properties that have a duplicate id value.
        //TODO: I will need to rethink how to approach it in this case
        // Also Note that these are EN files, not JP or KR
        List<string> filesToRemove =
        [
            "StoryTheaterPersonality",
            "StoryData"
            //Path.Combine("StoryData", "EN_3D102A.json"),
            //Path.Combine("StoryData", "EN_3D301B.json"),
            //Path.Combine("StoryData", "EN_P10916.json"),
            //Path.Combine("StoryData", "EN_S001A.json"),
        ];

        foreach (var file in filesToRemove)
        {
            localGameFiles.RemoveAll(gf => gf.Contains(file));
            allGameFiles.RemoveAll(gf => gf.Contains(file));
        }

        var localHash = localGameFiles.ToHashSet();
        var gameHash = allGameFiles.ToHashSet();

        // Tab 1 - New files that were added or removed
        var newFiles = allGameFiles.Where(f => !localHash.Contains(f)).ToArray();
        var removedFiles = localGameFiles.Where(f => !gameHash.Contains(f)).ToArray();

        // Tab 2 - Files that are in both lists will need to be read on both sides to determine if new fields were added,
        //         removed, modified, moved etc
        var existingFiles = localGameFiles.Intersect(allGameFiles).ToArray();

        var changedFiles = new List<FileArrayChanges>();
        
        if (MultithreadCheckbox.ButtonPressed)
        {
            Parallel.ForEach(existingFiles, filePath =>
            {
                var diff = CompareFiles(localPath, gamePath, filePath, isExported);
                if (HasChanges(diff))
                    changedFiles.Add(diff);
            });

            changedFiles = [.. changedFiles.OrderBy(o => o.File)];
        }
        else
        {
            foreach (var filePath in existingFiles)
            {
                var diff = CompareFiles(localPath, gamePath, filePath, isExported);
                if (HasChanges(diff))
                    changedFiles.Add(diff);
            }
        }

        Results.OpenResults(newFiles, removedFiles, changedFiles);
    }

    private void UserClickedCheckButton()
    {
        if (string.IsNullOrWhiteSpace(CLangNameInput.Text))
        {
            CLangTitle.Text = DEFAULT_CLANG_TEXT;
            return;
        }
        var settings = GlobalSettings.GetGlobalSettings();
        var cLangPath = $"{settings.GameLocation}/{settings.CUSTOM_LANGUAGES_SUFFIX}/{CLangNameInput.Text}";

        if (DirAccess.DirExistsAbsolute(cLangPath))
        {
            CLangTitle.Text = CLANG_FOUND;
            GlobalSettings.SetCustomLanguage(CLangNameInput.Text);
            return;
        }

        CLangTitle.Text = CLANG_NOT_FOUND;
    }

    private void UserClickedCreateButton()
    {
        var settings = GlobalSettings.GetGlobalSettings();
        var cLangFolderPath = $"{settings.GameLocation}/{settings.CUSTOM_LANGUAGES_SUFFIX}";
        var cLangPath = $"{cLangFolderPath}/{CLangNameInput.Text}";

        if (DirAccess.DirExistsAbsolute(cLangPath))
        {
            CLangTitle.Text = CLANG_ALREADY_CREATED;
            return;
        }

        // Create the main language folder
        DirAccess.MakeDirAbsolute(cLangPath);

        // Then add the default Limbus Company fonts inside it in the correct format
        DirAccess.MakeDirAbsolute($"{cLangPath}/Font");
        DirAccess.MakeDirAbsolute($"{cLangPath}/Font/Title");
        DirAccess.MakeDirAbsolute($"{cLangPath}/Font/Context");

        //TODO: If I want to make this more flexible, then I probably have to give users functionality to put their own fonts in as well?

        var title = FileAccess.Open($"{cLangPath}/Font/Title/Mikodacs.otf", FileAccess.ModeFlags.Write);
        title.StoreBuffer(Title.Data);
        title.Close();

        var context = FileAccess.Open($"{cLangPath}/Font/Context/Pretendard-Regular.ttf", FileAccess.ModeFlags.Write);
        context.StoreBuffer(Context.Data);
        context.Close();

        CLangTitle.Text = CLANG_CREATED;
        GlobalSettings.SetCustomLanguage(CLangNameInput.Text);
    }

    private static FileArrayChanges CompareFiles(string localPath, string gamePath, string filePath, bool isExported)
    {
        var localFile = File.ReadAllBytes(Path.Combine(localPath, filePath));
        var gameFile = File.ReadAllBytes(Path.Combine(gamePath, filePath));
        GD.Print($"STARTING TO PARSE {gamePath} and file {filePath}");
        var source = FileArray.Parse(gameFile);
        var target = FileArray.Parse(localFile);

        // If run in a Godot editor, the files stored in Godot folders are auto converted to Unix line breaks.
        // Because the game uses Windows line breaks even on the Linux version, convert the target line breaks to it.
        if (!isExported)
            target = target.ConvertLineBreak("\r\n");

        var diff = JSONArrayDiff.Compare(filePath, source, target);
        return diff;
    }
    

    private void UserChangedGameLocale(long index)
    {
        Results.HideResults();
        GlobalSettings.SetGameLocale((int)index);
    }

    private void UserClickedMultithreaded()
    {
        GlobalSettings.SetMultithreaded(MultithreadCheckbox.ButtonPressed);
    }

    private static bool HasChanges(FileArrayChanges compResult)
        => compResult.Changes.Any(dc => dc.Details.Count > 0);
}