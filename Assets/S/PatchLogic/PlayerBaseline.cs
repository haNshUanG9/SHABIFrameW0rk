using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;

// Stored in the player, outside the patchable YooAsset package.
[Serializable]
public sealed class PlayerBaseline
{
    public const string Resource = "PlayerBaseline";
    public string platform;
    public string version;
    public string[] aot;
    public string[] hashes;
    public string[] hot;

    public static string Hash(byte[] bytes)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(bytes));
    }

    public static PlayerBaseline Parse(TextAsset asset)
    {
        var data = asset ? JsonUtility.FromJson<PlayerBaseline>(asset.text) : null;
        if (data == null || string.IsNullOrEmpty(data.version) || string.IsNullOrEmpty(data.platform) ||
            data.aot == null || data.aot.Length == 0 || data.hashes?.Length != data.aot.Length ||
            data.hot == null || data.hot.Length == 0)
            throw new InvalidDataException("缺少有效的首包基线，请重新生成离线资源并构建客户端");
        return data;
    }

    public bool Accepts(string packageVersion) => packageVersion == version ||
        (!string.IsNullOrEmpty(packageVersion) && packageVersion.EndsWith("-for-" + version, StringComparison.Ordinal));

    public void CheckLists(string[] metadata, string[] assemblies)
    {
        if (!aot.SequenceEqual(metadata) || !hot.SequenceEqual(assemblies))
            throw new InvalidDataException($"程序集清单或顺序与首包 {version} 不一致");
    }

    public void CheckMetadata(int index, byte[] bytes)
    {
        if (bytes.Length == 0 || hashes[index] != Hash(bytes))
            throw new InvalidDataException($"{aot[index]} 与首包 {version} 不一致");
    }

    public static string[] ReadList(string text) => text
        .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal)).ToArray();
}
