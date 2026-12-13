using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public abstract class UIEventOwner : MonoBehaviour
{
    private List<Action> cleanup = new();

    protected void Listen(UnityEvent source, UnityAction handler)
    {
        source.AddListener(handler);
        OnCleanup(() => source.RemoveListener(handler));
    }

    protected void Listen<T>(UnityEvent<T> source, UnityAction<T> handler)
    {
        source.AddListener(handler);
        OnCleanup(() => source.RemoveListener(handler));
    }

    protected void Listen<T, U>(UnityEvent<T, U> source, UnityAction<T, U> handler)
    {
        source.AddListener(handler);
        OnCleanup(() => source.RemoveListener(handler));
    }

    internal void OnCleanup(Action action)
    {
        // A callback may close the page before the remaining bindings finish.
        if (cleanup == null) Safe(action);
        else cleanup.Add(action);
    }

    internal void RemoveListeners()
    {
        var actions = cleanup;
        if (actions == null) return;
        cleanup = null;
        for (int i = actions.Count - 1; i >= 0; i--) Safe(actions[i]);
    }

    internal static void Safe(Action action)
    {
        try { action(); }
        catch (Exception ex) { Debug.LogException(ex); }
    }
}
