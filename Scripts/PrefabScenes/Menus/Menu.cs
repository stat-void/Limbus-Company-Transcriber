using Godot;

namespace Void.LC.Tools.Transcriber.Scripts.PrefabScenes.Menus;

public abstract partial class Menu : Control
{
    /// <summary>
    /// Give the command for this view to be shown
    /// </summary>
    public virtual void Open()
    {
        Visible = true;
    }

    /// <summary>
    /// Give the command for this view to be hidden
    /// </summary>
    public virtual void Close()
    {
        Visible = false;
    }
}