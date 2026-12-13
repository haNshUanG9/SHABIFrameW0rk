using System;
using System.Collections.Generic;
using Common;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// A pool owns only idle instances. Rented objects follow their scene or parent.
public sealed class ObjectPool : Manager<ObjectPool>
{
    private readonly Dictionary<string, Stack<GameObject>> idle = new();
    private readonly Dictionary<GameObject, string> rented = new();
    private readonly List<GameObject> destroyed = new();

    public async UniTask<GameObject> RentAsync(string address, Transform parent = null,
        Action<GameObject> initialize = null, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!ReferenceEquals(parent, null) && !parent) throw new OperationCanceledException();
        GameObject item = null;
        if (idle.TryGetValue(address, out var stack))
            while (!item && stack.Count > 0) item = stack.Pop();
        try
        {
            if (!item) item = await Game.Res.InstantiateInactiveAsync(address, parent, token);
            else item.transform.SetParent(parent, false);
            if (!this || (!ReferenceEquals(parent, null) && !parent)) throw new OperationCanceledException();
            if (!parent) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(item,
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            foreach (var component in item.GetComponents<IResetable>()) component.OnReset();
            initialize?.Invoke(item);
            token.ThrowIfCancellationRequested();
            item.SetActive(true);
            rented.Add(item, address);
            return item;
        }
        catch
        {
            if (item) Destroy(item);
            throw;
        }
    }

    public void Return(GameObject item)
    {
        if (!item || !rented.Remove(item, out var address)) throw new ArgumentException("对象未租出或已归还");
        try
        {
            item.SetActive(false);
            foreach (var component in item.GetComponents<IResetable>()) component.OnReturn();
            item.transform.SetParent(transform, false);
            if (!idle.TryGetValue(address, out var stack)) idle.Add(address, stack = new Stack<GameObject>());
            stack.Push(item);
        }
        catch
        {
            if (item) Destroy(item);
            throw;
        }
    }

    public void Clear()
    {
        foreach (var stack in idle.Values)
            foreach (var item in stack) if (item) Destroy(item);
        idle.Clear();
    }

    private void LateUpdate()
    {
        foreach (var item in rented.Keys) if (!item) destroyed.Add(item);
        foreach (var item in destroyed) rented.Remove(item);
        destroyed.Clear();
    }
}

namespace Common
{
    // Called on the prefab root while inactive. First rent can precede Awake.
    public interface IResetable
    {
        void OnReset();
        void OnReturn() { }
    }
}
