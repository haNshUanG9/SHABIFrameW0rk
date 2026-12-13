using System.Collections.Generic;

namespace Net.Helper
{
    /// <summary>
    /// 源码位置信息, 用于Rpc方法出错时输出 文件:行号
    /// </summary>
    public class SequencePoint
    {
        public string FilePath;
        public int StartLine;

        public SequencePoint() { }

        public SequencePoint(string filePath, int startLine)
        {
            StartLine = startLine;
            FilePath = filePath;
        }
    }

    /// <summary>
    /// Rpc方法源码位置缓存, 数据来自 ProjectSettings/gdnet/sourceCodeTextPoint.json
    /// </summary>
    public class ScriptHelper
    {
        private static Dictionary<string, SequencePoint> cache;
        public static Dictionary<string, SequencePoint> Cache
        {
            get
            {
                if (cache == null)
                    cache = PersistHelper.Deserialize<Dictionary<string, SequencePoint>>("sourceCodeTextPoint.json");
                return cache;
            }
        }
    }
}
