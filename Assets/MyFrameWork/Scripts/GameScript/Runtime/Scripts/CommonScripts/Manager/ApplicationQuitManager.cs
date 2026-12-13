using System;
using UnityEngine;

public class ApplicationQuitManager: Manager<ApplicationQuitManager>
{
    private Action _action;
    public void AddQuitAction( Action action)
    {
        _action += action;
    }
    public void RemoveQuitAction(Action action)
    {
        _action -= action;
    }
    private void Executive()
    {
        _action?.Invoke();
    }
    void OnApplicationQuit()
    {
        Debug.Log("程序退出！");
        // 在这里执行你的清理或保存操作
        Executive();
    }

    
}