using UnityEngine;
using UnityEditor;
using System.IO;
 
public class LightmapExport : ScriptableObject
{    
    [MenuItem ("CUSTOM/Duplicate Texture")]
    static void DoRecord()
    {
        // validate selection and readability, refresh the AssetDatabase
        Texture2D lightmapTexture = Selection.activeObject as Texture2D;
        if (lightmapTexture == null)
        {
            EditorUtility.DisplayDialog("Duplicate Texture", "Select a Texture2D asset first.", "");
            return;
        }
        if (!lightmapTexture.isReadable)
        {
            EditorUtility.DisplayDialog("Duplicate Texture",
                "'" + lightmapTexture.name + "' is not readable. Enable Read/Write in its import settings and try again.", "");
            return;
        }

        byte[] myBytes = lightmapTexture.EncodeToPNG();
        string filename = lightmapTexture.name + "Duplicate.png";
        File.WriteAllBytes(Path.Combine(Application.dataPath, filename), myBytes);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Texture Duplicated", "Selected Texture2D saved in Assets/ as: " + filename, "");
    }
 }