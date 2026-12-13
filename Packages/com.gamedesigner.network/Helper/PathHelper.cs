using System;
using System.IO;
using System.Text;

namespace Net.Helper
{
    /// <summary>
    /// 文件路径助手类——统一使用正斜杠 / 作为路径分隔符
    /// </summary>
    public class PathHelper
    {
        /// <summary>统一使用的路径分隔符</summary>
        public const char Separator = '/';

        /// <summary>
        /// 规范化路径：所有反斜杠统一为正斜杠，并折叠多余的连续斜杠（保留协议 :// 与 UNC // 前缀）
        /// </summary>
        public static string Normalize(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            path = path.Replace('\\', '/');
            var start = 0;
            if (path.StartsWith("//", StringComparison.Ordinal))
                start = 2; // UNC/网络路径前缀
            var schemeIndex = path.IndexOf("://", StringComparison.Ordinal);
            if (schemeIndex >= 0)
                start = schemeIndex + 3; // http:// file:// 等协议, 从 :// 之后开始折叠
            var builder = new StringBuilder(path.Length);
            builder.Append(path, 0, start);
            var lastIsSeparator = false;
            for (var i = start; i < path.Length; i++)
            {
                var c = path[i];
                if (c == '/')
                {
                    if (lastIsSeparator)
                        continue;
                    lastIsSeparator = true;
                }
                else
                {
                    lastIsSeparator = false;
                }
                builder.Append(c);
            }
            return builder.ToString();
        }

        /// <summary>
        /// 获取相对路径（一律返回正斜杠 / 分隔，不再做平台分隔符转换）
        /// </summary>
        /// <param name="root">根目录路径</param>
        /// <param name="fullPath">完整路径</param>
        /// <param name="isRevise">保留参数以兼容旧调用（结果统一为 /，不受平台影响）</param>
        /// <returns>相对路径</returns>
        public static string GetRelativePath(string root, string fullPath, bool isRevise = false)
        {
            root = Normalize(root);
            fullPath = Normalize(fullPath);
            if (!root.EndsWith("/"))
                root += "/";
            var rootPathUri = new Uri(root);
            var fullPathUri = new Uri(fullPath);
            var relativeUri = rootPathUri.MakeRelativeUri(fullPathUri);
            var relativePath = relativeUri.ToString();
            return Normalize(relativePath);
        }

        /// <summary>
        /// 获取相对路径（按指定分隔符对结果做替换，供需要自定义分隔符的场景使用）
        /// </summary>
        public static string GetRelativePath(string root, string fullPath, char oldSeparator, char replaceSeparator)
        {
            var rootPathUri = new Uri(Normalize(root));
            var fullPathUri = new Uri(Normalize(fullPath));
            var relativeUri = rootPathUri.MakeRelativeUri(fullPathUri);
            var relativePath = relativeUri.ToString();
            return PlatformReplace(relativePath, oldSeparator, replaceSeparator);
        }

        /// <summary>
        /// 组合多个路径片段（统一正斜杠 / 拼接）
        /// </summary>
        public static string Combine(params string[] paths)
        {
            var builder = new StringBuilder();
            foreach (var path in paths)
            {
                if (string.IsNullOrEmpty(path))
                    continue;
                var segment = Normalize(path);
                if (builder.Length == 0)
                {
                    builder.Append(segment);
                }
                else
                {
                    if (builder[builder.Length - 1] == '/' && segment.Length > 0 && segment[0] == '/')
                        segment = segment.TrimStart('/');
                    else if (builder[builder.Length - 1] != '/' && segment.Length > 0 && segment[0] != '/')
                        builder.Append('/');
                    builder.Append(segment);
                }
            }
            var fullPath = builder.ToString();
            if (fullPath.Length > 1 && fullPath[fullPath.Length - 1] == '/' &&
                !(fullPath.Length >= 2 && fullPath[fullPath.Length - 2] == ':')) // 保留盘符根如 C:/
                fullPath = fullPath.TrimEnd('/');
            return fullPath;
        }

        /// <summary>
        /// 规范化路径分隔符：统一为正斜杠 /（不再按平台区分为反斜杠）
        /// </summary>
        public static string PlatformReplace(string path)
        {
            return Normalize(path);
        }

        /// <summary>
        /// 将路径中的 / 与 \ 统一替换为目标分隔符
        /// </summary>
        public static string PlatformReplace(string path, char separator)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            path = Normalize(path);
            if (separator == '/')
                return path;
            path = path.Replace('/', separator);
            var separators = $"{separator}{separator}";
            while (path.Contains(separators))
                path = path.Replace(separators, separator.ToString());
            return path;
        }

        /// <summary>
        /// 将路径中的旧分隔符替换为新分隔符，并折叠连续的新分隔符
        /// </summary>
        public static string PlatformReplace(string path, char oldSeparator, char replaceSeparator)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            path = path.Replace(oldSeparator, replaceSeparator);
            var separators = $"{replaceSeparator}{replaceSeparator}";
            while (path.Contains(separators))
                path = path.Replace(separators, replaceSeparator.ToString());
            return path;
        }

        /// <summary>
        /// 在父目录中查找第一个匹配的文件
        /// </summary>
        /// <param name="searchPattern">文件搜索模式（如 *.json）</param>
        /// <returns>找到的第一个文件路径，未找到返回空字符串</returns>
        public static string FindParentFile(string searchPattern)
        {
            var files = FindParentFiles(searchPattern);
            return files.Length > 0 ? files[0] : string.Empty;
        }

        /// <summary>
        /// 在父目录中查找所有匹配的文件（返回路径统一为正斜杠 /）
        /// </summary>
        /// <param name="searchPattern">文件搜索模式</param>
        /// <returns>匹配到的文件路径数组</returns>
        public static string[] FindParentFiles(string searchPattern)
        {
            var currentDirectory = Directory.GetCurrentDirectory();
            while (!string.IsNullOrEmpty(currentDirectory))
            {
                var files = Directory.GetFiles(currentDirectory, searchPattern, SearchOption.TopDirectoryOnly);
                if (files.Length > 0)
                {
                    var result = new string[files.Length];
                    for (var i = 0; i < files.Length; i++)
                        result[i] = Normalize(files[i]);
                    return result;
                }
                currentDirectory = Directory.GetParent(currentDirectory)?.FullName;
            }
            return Array.Empty<string>();
        }
    }
}