using Godot;
using System;
using Void.LC.Tools.Transcriber.Scripts.Settings;

namespace Void;

public partial class InputListener : Node
{
    private bool _fullscreenToggle = false;

    public override void _Ready()
    {
        _fullscreenToggle = GlobalSettings.GetGlobalSettings().FullScreen;
        RefreshViewState();
    }

    public override void _Input(InputEvent @event)
    {
        // This isn't complicated enough to build with input actions
        if (@event is InputEventKey keyEvent && keyEvent.Pressed)
        {
            if (keyEvent.Keycode == Key.F1)
            {
                _fullscreenToggle = !_fullscreenToggle;
                GlobalSettings.SetFullscreen(_fullscreenToggle);
                RefreshViewState();
            }
        }
    }


    private void RefreshViewState()
    {
        var displayMode = _fullscreenToggle ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        DisplayServer.WindowSetMode(displayMode);
    }

}
