using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// Main-thread waits. A group controls the waits currently in flight, a token owns a whole sequence.
public sealed class GameTimers : Manager<GameTimers>
{
    private sealed class Wait
    {
        public string Group;
        public bool Paused, Cancelled;
    }

    private readonly List<Wait> active = new();
    public int Count => active.Count;

    public UniTask Delay(float seconds, CancellationToken token = default, string group = null, bool unscaled = false) =>
        Run(seconds, 0, null, null, 1, token, group, unscaled);

    public UniTask Frames(int frames, CancellationToken token = default, string group = null)
    {
        if (frames < 1) throw new ArgumentOutOfRangeException(nameof(frames));
        return Run(0, frames, null, null, 1, token, group, false);
    }

    public UniTask Until(Func<bool> condition, CancellationToken token = default, string group = null) =>
        Run(0, 0, condition ?? throw new ArgumentNullException(nameof(condition)), null, 1, token, group, false);

    public UniTask Repeat(float seconds, Action tick, int count = -1, CancellationToken token = default,
        string group = null, bool unscaled = false)
    {
        if (count < -1 || count == 0) throw new ArgumentOutOfRangeException(nameof(count));
        return Run(seconds, 0, null, tick ?? throw new ArgumentNullException(nameof(tick)), count, token, group, unscaled);
    }

    public void Pause(string group) => Change(group, true, false);
    public void Resume(string group) => Change(group, false, false);
    public void Cancel(string group) => Change(group, false, true);

    private void Change(string group, bool paused, bool cancel)
    {
        if (string.IsNullOrWhiteSpace(group)) throw new ArgumentException("请指定计时组", nameof(group));
        foreach (var wait in active)
        {
            if (wait.Group != group) continue;
            wait.Paused = paused;
            wait.Cancelled |= cancel;
        }
    }

    private async UniTask Run(float seconds, int frames, Func<bool> condition, Action tick, int count,
        CancellationToken token, string group, bool unscaled)
    {
        if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        token.ThrowIfCancellationRequested();
        var wait = new Wait { Group = group };
        active.Add(wait);
        try
        {
            float elapsed = 0;
            while (true)
            {
                await UniTask.NextFrame();
                token.ThrowIfCancellationRequested();
                if (!this || wait.Cancelled) throw new OperationCanceledException();
                if (wait.Paused) continue;
                if (frames > 0 && --frames > 0) continue;
                if (condition != null && !condition()) continue;
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                if (elapsed < seconds) continue;
                tick?.Invoke();
                if (count > 0 && --count == 0) return;
                elapsed = seconds > 0 ? Mathf.Min(elapsed - seconds, seconds) : 0;
            }
        }
        finally { active.Remove(wait); }
    }
}
