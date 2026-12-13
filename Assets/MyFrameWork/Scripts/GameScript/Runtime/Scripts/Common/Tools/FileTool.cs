using System;
using System.IO;

namespace Common
{
    // Local files only. Packaged game content is loaded through Game.Res.
    public static class FileTool
    {
        private static void EnsureDirectory(string path)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        }

        public static void CreateFile(string path)
        {
            EnsureDirectory(path);
            using var stream = File.Open(path, FileMode.OpenOrCreate, FileAccess.Write);
        }

        public static void WriteFile(string path, string content)
        {
            EnsureDirectory(path);
            File.WriteAllText(path, content);
        }

        public static void WriteLine(string path, string line)
        {
            EnsureDirectory(path);
            File.AppendAllText(path, line + Environment.NewLine);
        }

        public static string ReadAllText(string path) => File.Exists(path) ? File.ReadAllText(path) : null;
        public static string[] ReadAllLines(string path) => File.Exists(path) ? File.ReadAllLines(path) : null;
        public static void DeleteFile(string path) => File.Delete(path);

        public static string[] GetFiles(string directory, string searchPattern = "*") =>
            Directory.Exists(directory) ? Directory.GetFiles(directory, searchPattern) : Array.Empty<string>();
    }
}
