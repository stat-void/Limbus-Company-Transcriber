using Godot;
using Void.LC.Tools.Transcriber.Scripts.PrefabScenes.Menus.Transcriber;

namespace Void.LC.Tools.Transcriber.Scripts.PrefabScenes;

/// <summary>
/// View that should be listening and handling which window/tab/thing to currently display to the user
/// </summary>
public partial class MenuManager : Control
{
    [Export] protected TranscriberMenu Transcriber;

    private bool _initialized = false;

    public override void _Ready()
    {
        this.Visible = true;

        if (!_initialized)
            HideAllMenus();
    }

    public void InitializerFinished()
    {
        _initialized = true;
        Transcriber.Open();
    }

    private void HideAllMenus()
    {
        Transcriber.Visible = false;
    }

}
