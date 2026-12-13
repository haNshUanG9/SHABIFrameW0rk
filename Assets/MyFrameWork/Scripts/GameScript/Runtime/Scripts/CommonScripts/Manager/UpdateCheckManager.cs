using System;
using UnityEngine;

public class UpdateCheckManager:Manager<UpdateCheckManager>
{
    private Action actionUpdate;
    private Action actionFixedUpdate;

    public void AddUpdate(Action action)
    {
        actionUpdate += action;
    }
    public void AddFixedUpdate(Action action)
    {
        actionFixedUpdate += action;
    }
    private void Update()
    {
        actionUpdate?.Invoke();
    }

    private void FixedUpdate()
    {
        actionFixedUpdate?.Invoke();
    }

    /// <summary>
    /// 移除FixUpdate事件
    /// </summary>
    /// <param name="action"></param>
    public void RemoveFixedUpdate(Action action)
    {
        actionFixedUpdate -= action;
	}
}