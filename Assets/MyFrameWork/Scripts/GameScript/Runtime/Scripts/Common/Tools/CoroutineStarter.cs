using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class FrameProcessor
{
    // 分帧执行入口
    public static void ExecuteInBatches<T>(
        List<T> dataList, 
        Action<T> processAction, 
        Action onComplete = null)
    {
        var runner = Game.Coroutines;
        runner.StartCoroutine(ProcessCoroutine(dataList, processAction, onComplete, runner.count));
    }

    private static IEnumerator ProcessCoroutine<T>(
        List<T> dataList,
        Action<T> processAction,
        Action onComplete,
        int batchSize)
    {
        int totalProcessed = 0;
        while (totalProcessed < dataList.Count)
        {
            int end = Mathf.Min(totalProcessed + batchSize, dataList.Count);
            for (int i = totalProcessed; i < end; i++)
            {
                processAction(dataList[i]);
            }
            totalProcessed = end;
        
            // 动态调整分帧间隔（帧耗时<8ms时自动增大batchSize）
            if (Time.deltaTime * 1000 < 8) batchSize *= 2;
            else batchSize = Mathf.Max(1, batchSize / 2);
        
            yield return null; // 每帧处理一个批次
        }
    
        onComplete?.Invoke();
    }



    
}

public class CoroutineStarter : Manager<CoroutineStarter>
{
    // 添加协程控制接口
    public int count = 12;
    public new Coroutine StartCoroutine(IEnumerator routine) 
    {
        return base.StartCoroutine(routine);
    }

    public void StopProcessorCoroutine(Coroutine coroutine)
    {
        if (coroutine != null)
            StopCoroutine(coroutine);
    }
}
