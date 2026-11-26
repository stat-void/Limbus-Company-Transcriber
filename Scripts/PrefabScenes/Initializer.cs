using Godot;
using System;
using Void.LC.Tools.Transcriber.Scripts.Settings;

namespace Void.LC.Tools.Transcriber.Scripts.PrefabScenes;

public partial class Initializer : Control
{
    public static event Action OnReadyToContinue;

    private const string NOT_FOUND = "Limbus Company data not found. Use the following button to open the directory location for the game.\nOn Steam - right-click Limbus Company, then go to 'Manage -> Browse local files'. copy the opened location path into the dialog box";
    private const string FOUND = "Limbus Company data found. Can proceed to transcriber.";

    [Export] protected RichTextLabel NotFoundStatusText;
    [Export] protected Button PickDirectoryButton;
    [Export] protected Button SuccessContinueButton;
    [Export] protected FileDialog GameFolderPicker;
    [Export] protected MenuManager Menu;

    public override void _Ready()
    {
        GD.Print("eh?");
        Visible = true;
        GameFolderPicker.Visible = false;
        BindEvents();
        CheckGamePathFound();

        // After the first successful setup, we might as well skip directly to the transcriber if the game is found
        if (SuccessContinueButton.Visible)
            UserClickedContinueButton();
        
        GD.Print("what?");
    }

    private void BindEvents()
    {
        GameFolderPicker.DirSelected += UserSelectedPath;
        PickDirectoryButton.Pressed += UserClickedDirFinder;
        SuccessContinueButton.Pressed += UserClickedContinueButton;
    }

    private void CheckGamePathFound()
    {
        var path = GlobalSettings.GetGlobalSettings().GameLocation;
        if (string.IsNullOrWhiteSpace(path) || !GlobalSettings.VerifyGameLocation(path))
            PathNotFound();
        else
            PathFound();
    }

    private void PathNotFound()
    {
        GD.Print("Path not found");
        GameFolderPicker.Visible = false;
        PickDirectoryButton.Visible = true;
        SuccessContinueButton.Visible = false;
        NotFoundStatusText.Text = NOT_FOUND;
    }

    private void PathFound()
    {
        GD.Print("Path found");
        PickDirectoryButton.Visible = false;
        SuccessContinueButton.Visible = true;
        NotFoundStatusText.Text = FOUND;
    }

    // --------------------- //
    // --------------------- //
    //   User interactions   //
    // --------------------- //
    // --------------------- //

    private void UserClickedDirFinder()
    {
        var os = OS.GetName();
        if (os == "Android")
        {
            /*
            Android has a preset location
            This likely won't work either I think? By default, apps should only be able to read internal storage if rooted, which also works
            the other way around for inserting custom language data. Also, LC can't run if the device is rooted.
            The only way is then to connect the device to a PC .-.
            */
            return;
        }

        // Default PC route
        GameFolderPicker.Visible = true;
    }

    private void UserClickedContinueButton()
    {
        Menu.InitializerFinished();
        Visible = false;
    }


    private void UserSelectedPath(string dir)
    {
        var gameFound = GlobalSettings.TrySetGameLocation(dir);

        if (!gameFound)
            PathNotFound();
        else
            PathFound();
    }
}
