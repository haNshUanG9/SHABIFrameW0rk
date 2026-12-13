using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System;

public static class AdvancedTimer
{
    private static Dictionary<string, TimerData> timers = new Dictionary<string, TimerData>();
    public static string LogPath = Application.streamingAssetsPath+"/TimeLogs/"; // 默认Windows路径（按需修改）

    // 修改后的StartTimer方法
    public static void StartTimer(string description, string timerName = "default")
    {
        if (timerName.Equals("default"))
        {
            timerName = description;
        }
        if (timers.ContainsKey(timerName))
        {
            // 方案1：自动重命名
            string newName = $"{timerName}_{DateTime.Now:HHmmssfff}";
            Debug.LogWarning($"自动重命名 {timerName} → {newName}");
            timerName = newName;
        
            // 方案2：直接报错（二选一）
            // throw new ArgumentException($"Timer {timerName} already exists!");
        }
    
        timers[timerName] = new TimerData {
            startTime = Time.realtimeSinceStartup,
            description = description
        };
    }


    // 结束计时器并保存
    public static float EndTimer(string timerName = "default",Action action = null)
    {
        if (!timers.ContainsKey(timerName))
        {
            Debug.LogWarning($"Timer {timerName} not found!");
            return -1;
        }

        var data = timers[timerName];
        float duration = Time.realtimeSinceStartup - data.startTime;
        
        // 生成日志条目
        string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] " +
                          $"Description: {data.description}, " +
                          $"Duration: {duration:F2}s\n";

        // 写入文件
        SaveToFile(logEntry);
        
        Debug.Log($"[Timer] {data.description}: {duration:F2}s");
        action?.Invoke();
        timers.Remove(timerName);
        return duration;
    }

    private static void SaveToFile(string content)
    {
        try
        {
            Directory.CreateDirectory(LogPath);
            File.AppendAllText(Path.Combine(LogPath, "timelog.txt"), content);
        }
        catch (Exception e)
        {
            Debug.LogError($"Save failed: {e.Message}");
        }
    }

    private struct TimerData
    {
        public float startTime;
        public string description;
    }
}