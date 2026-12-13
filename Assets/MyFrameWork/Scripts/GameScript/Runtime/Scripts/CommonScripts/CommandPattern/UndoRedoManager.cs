using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Windsmoon;

public class UndoRedoManager :Manager<UndoRedoManager>
{
    #region fields
    private  CommandPool commandPool;
    #endregion

    #region properties
    public  CommandPool CommandPool
    {
        get
        {
            return commandPool;
        }
    }
    #endregion

    #region methods
    public void Gen()
    {
        commandPool = new CommandPool(10000);
    }

    private  void Undo()
    {
        string info = commandPool.GetNextUndoCommandInfo();
        Debug.Log(info);
        commandPool.Undo();
        Debug.Log(commandPool.ToString());
    }

    private  void Redo()
    {
        string info = commandPool.GetNextRedoCommandInfo();
        Debug.Log(info);
        commandPool.Redo();
        Debug.Log(commandPool.ToString());
    }
#endregion
}