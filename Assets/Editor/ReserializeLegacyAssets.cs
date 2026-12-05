using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Finds binary serialized files saved with a format older than Unity 2019.1
/// (the ones that trigger "Serialized files [version N] before 2019.1 are deprecated")
/// and re-saves them with the current format.
/// </summary>
public static class ReserializeLegacyAssets
{
    // Serialized file format versions below this value predate Unity 2019.1.
    private const uint FirstSupportedVersion = 19;

    private static readonly string[] AssetExtensions =
    {
        ".mat", ".asset", ".prefab", ".unity", ".physicmaterial", ".flare", ".anim",
        ".controller", ".terrainlayer", ".guiskin", ".fontsettings", ".cubemap", ".rendertexture"
    };

    [MenuItem("Tools/Legacy Assets/Log Legacy Serialized Files")]
    private static void LogLegacyFiles()
    {
        List<string> files = FindLegacyFiles();
        Debug.Log(BuildReport("Legacy serialized files found", files));
    }

    [MenuItem("Tools/Legacy Assets/Reserialize Legacy Serialized Files...")]
    private static void ReserializeLegacyFiles()
    {
        List<string> files = FindLegacyFiles();
        if (files.Count == 0)
        {
            EditorUtility.DisplayDialog("Reserialize Legacy Assets", "No legacy serialized files found.", "OK");
            return;
        }

        bool confirmed = EditorUtility.DisplayDialog(
            "Reserialize Legacy Assets",
            $"{files.Count} files use a serialization format older than Unity 2019.1.\n\n" +
            "They will be re-saved with the current format (the full list is logged to the Console).\n" +
            "Make sure your work is committed so you can review the changes in Git.",
            "Reserialize",
            "Cancel");

        Debug.Log(BuildReport("Legacy serialized files to reserialize", files));
        if (!confirmed)
        {
            return;
        }

        AssetDatabase.ForceReserializeAssets(files, ForceReserializeAssetsOptions.ReserializeAssets);
        AssetDatabase.SaveAssets();

        List<string> remaining = FindLegacyFiles();
        Debug.Log(BuildReport($"Reserialized {files.Count - remaining.Count} of {files.Count} files. Still legacy", remaining));
    }

    private static List<string> FindLegacyFiles()
    {
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        var result = new List<string>();

        foreach (string path in Directory.EnumerateFiles(Application.dataPath, "*", SearchOption.AllDirectories))
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (AssetExtensions.Contains(extension) && IsLegacySerializedFile(path))
            {
                result.Add(ToProjectRelativePath(projectRoot, path));
            }
        }

        string projectSettings = Path.Combine(projectRoot, "ProjectSettings");
        foreach (string path in Directory.EnumerateFiles(projectSettings, "*.asset", SearchOption.TopDirectoryOnly))
        {
            if (IsLegacySerializedFile(path))
            {
                result.Add(ToProjectRelativePath(projectRoot, path));
            }
        }

        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    private static bool IsLegacySerializedFile(string path)
    {
        var header = new byte[16];
        using (FileStream stream = File.OpenRead(path))
        {
            if (stream.Read(header, 0, header.Length) < header.Length)
            {
                return false;
            }
        }

        // Text (YAML) files are never legacy binary files.
        if (header[0] == '%' && header[1] == 'Y' && header[2] == 'A' && header[3] == 'M' && header[4] == 'L')
        {
            return false;
        }

        // The format version is a big-endian uint32 at byte offset 8 of the header.
        uint version = (uint)(header[8] << 24 | header[9] << 16 | header[10] << 8 | header[11]);
        return version < FirstSupportedVersion;
    }

    private static string ToProjectRelativePath(string projectRoot, string fullPath)
    {
        return Path.GetRelativePath(projectRoot, fullPath).Replace('\\', '/');
    }

    private static string BuildReport(string title, List<string> files)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"{title}: {files.Count}");
        foreach (string file in files)
        {
            builder.AppendLine("  " + file);
        }
        return builder.ToString();
    }
}
