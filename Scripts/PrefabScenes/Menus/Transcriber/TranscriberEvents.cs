using System;

namespace Void.LC.Tools.Transcriber.Scripts.PrefabScenes.Menus.Transcriber;

public static class TranscriberEvents
{
    public static event Action OnTranscriberProgressStarted;
    public static event Action OnTranscriberProgressEnded;

    public static void NotifyProgressStarted()
        => OnTranscriberProgressStarted?.Invoke();

    public static void NotifyProgressEnded()
        => OnTranscriberProgressEnded?.Invoke();
}