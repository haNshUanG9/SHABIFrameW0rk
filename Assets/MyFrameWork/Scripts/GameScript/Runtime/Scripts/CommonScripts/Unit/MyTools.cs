using System;
using System.Collections.Generic;

public static class MyTools
{
    public static T StringToEnum<T>(string value, T defaultValue = default) where T : struct, Enum
    {
        if (Enum.TryParse<T>(value, true, out T result))
            return result;
        return defaultValue;
    }

    public static bool IntToBool(int e)
    {
        return e == 1;
    }
    public static int BoolToInt(bool e)
    {
        return e ? 1 : 0;
    }
    public static string IntBoolToString(int e)
    {
        return BoolToString(IntToBool(e));
    }
    public static int StringBoolToInt(string e)
    {
        return BoolToInt(StringToBool(e));
    }
    public static bool StringToBool(string e)
    {
        return e == "是";
    }
    public static string BoolToString(bool e)
    {
        return e ? "是" : "否";
    }

    public static void RemoveItemFormStack<T>(Stack<T> myStack, T item)
    {
        var tempStack = new Stack<T>();
        var removed = false;
        while (myStack.Count > 0)
        {
            var element = myStack.Pop();
            if (element.Equals(item) && !removed)
            {
                removed = true;
            }
            else
            {
                tempStack.Push(element);
            }
        }
        // 将临时栈中的元素转回原栈
        while (tempStack.Count > 0)
        {
            myStack.Push(tempStack.Pop());
        }

    }

    /// <summary>
    /// 精准移除栈中目标元素（解决顺序错误问题）
    /// </summary>
    public static void RemoveItemFormStack<T>(Stack<T> source, Predicate<T> match)
    {
        // 临时存储容器（保持元素原始顺序）
        var bufferList = new List<T>();

        // Phase1：卸货操作
        while (source.Count > 0)
            bufferList.Add(source.Pop());

        // Phase2：精准过滤
        bufferList.RemoveAll(match);

        // Phase3：恢复顺序（逆向重建原栈结构）
        for (int i = bufferList.Count - 1; i >= 0; i--)
            source.Push(bufferList[i]);
    }
}
