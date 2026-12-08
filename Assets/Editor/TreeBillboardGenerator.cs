using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Creates a LODGroup version of the selected tree prefabs: LOD0 is the original mesh and LOD1 is a
/// pair of crossed quads with a picture of the tree. The source assets are not modified.
/// </summary>
public static class TreeBillboardGenerator
{
    private const string MenuPath = "Tools/Island/Generate Tree Billboards";
    private const string OutputRoot = "Assets/GeneratedTreeBillboards";
    private const string CaptureShaderName = "Hidden/Island/Tree Billboard Capture";
    private const string BillboardShaderName = "Island/Tree Billboard (URP)";

    private const int CellWidth = 256;           // One view. The atlas holds two views side by side.
    private const int CellHeight = 512;
    private const int SuperSampling = 2;
    private const int DilationPasses = 16;
    private const float BillboardDistance = 120f;       // Meters from the camera where the billboard takes over.
    private const float CameraFieldOfView = 60f;        // Vertical FOV of the game camera.
    private const float CullScreenHeight = 0.005f;

    private struct TreePart
    {
        public Mesh Mesh;
        public Material[] Materials;
        public Matrix4x4 Matrix;     // Relative to the tree pivot.
        public MeshRenderer Source;
    }

    [MenuItem(MenuPath)]
    private static void GenerateSelected()
    {
        List<string> created = new List<string>();
        foreach (GameObject source in Selection.GetFiltered<GameObject>(SelectionMode.Assets))
        {
            string path = Generate(source);
            if (path != null)
            {
                created.Add(path);
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Tree billboards: created {created.Count} prefab(s).\n{string.Join("\n", created)}");
    }

    [MenuItem(MenuPath, true)]
    private static bool CanGenerate()
    {
        return Selection.GetFiltered<GameObject>(SelectionMode.Assets).Length > 0;
    }

    private static string Generate(GameObject source)
    {
        List<TreePart> parts = CollectParts(source);
        if (parts.Count == 0)
        {
            Debug.LogWarning($"Tree billboards: '{source.name}' has no MeshRenderer, skipped.", source);
            return null;
        }

        GetTreeSize(parts, out float halfWidth, out float minY, out float maxY);

        string folder = $"{OutputRoot}/{source.name}";
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();

        Texture2D atlas = SaveAtlas(Capture(parts, halfWidth, minY, maxY), $"{folder}/{source.name}_Billboard.png");

        Material material = new Material(Shader.Find(BillboardShaderName)) { enableInstancing = true };
        material.SetTexture("_MainTex", atlas);
        material = SaveAsset(material, $"{folder}/{source.name}_Billboard.mat");

        Mesh mesh = SaveAsset(BuildCrossMesh(halfWidth, minY, maxY), $"{folder}/{source.name}_Billboard.asset");

        return SavePrefab(source, parts, mesh, material, $"{folder}/{source.name}_LOD.prefab");
    }

    private static List<TreePart> CollectParts(GameObject source)
    {
        List<TreePart> parts = new List<TreePart>();
        Matrix4x4 removePosition = Matrix4x4.Translate(-source.transform.position);
        foreach (MeshRenderer renderer in source.GetComponentsInChildren<MeshRenderer>())
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null)
            {
                continue;
            }

            parts.Add(new TreePart
            {
                Mesh = filter.sharedMesh,
                Materials = renderer.sharedMaterials,
                Matrix = removePosition * renderer.transform.localToWorldMatrix,
                Source = renderer
            });
        }

        return parts;
    }

    private static void GetTreeSize(List<TreePart> parts, out float halfWidth, out float minY, out float maxY)
    {
        halfWidth = 0f;
        minY = float.MaxValue;
        maxY = float.MinValue;
        foreach (TreePart part in parts)
        {
            Bounds bounds = part.Mesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                    (corner & 4) == 0 ? -1f : 1f);
                Vector3 point = part.Matrix.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, sign));
                halfWidth = Mathf.Max(halfWidth, Mathf.Abs(point.x), Mathf.Abs(point.z));
                minY = Mathf.Min(minY, point.y);
                maxY = Mathf.Max(maxY, point.y);
            }
        }
    }

    private static Color[] Capture(List<TreePart> parts, float halfWidth, float minY, float maxY)
    {
        int width = CellWidth * 2 * SuperSampling;
        int height = CellHeight * SuperSampling;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32,
            RenderTextureReadWrite.sRGB);

        Shader captureShader = Shader.Find(CaptureShaderName);
        List<Material> temporaryMaterials = new List<Material>();
        CommandBuffer commands = new CommandBuffer { name = "Tree Billboard Capture" };
        commands.SetRenderTarget(target);
        commands.ClearRenderTarget(true, true, Color.clear);

        float halfHeight = (maxY - minY) * 0.5f;
        float distance = halfWidth * 2f + 1f;
        Matrix4x4 projection = Matrix4x4.Ortho(-halfWidth, halfWidth, -halfHeight, halfHeight, 0.01f, distance * 2f);

        for (int view = 0; view < 2; view++)
        {
            Quaternion rotation = Quaternion.Euler(0f, view * 90f, 0f);
            Vector3 position = new Vector3(0f, minY + halfHeight, 0f) - rotation * Vector3.forward * distance;
            Matrix4x4 viewMatrix = Matrix4x4.Scale(new Vector3(1f, 1f, -1f))
                * Matrix4x4.TRS(position, rotation, Vector3.one).inverse;

            commands.SetViewport(new Rect(view * width / 2, 0, width / 2, height));
            commands.SetViewProjectionMatrices(viewMatrix, projection);

            foreach (TreePart part in parts)
            {
                for (int i = 0; i < part.Mesh.subMeshCount && i < part.Materials.Length; i++)
                {
                    Material material = CreateCaptureMaterial(captureShader, part.Materials[i]);
                    temporaryMaterials.Add(material);
                    commands.DrawMesh(part.Mesh, part.Matrix, material, i, 0);
                }
            }
        }

        Graphics.ExecuteCommandBuffer(commands);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D readback = new Texture2D(width, height, TextureFormat.RGBA32, false);
        readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        RenderTexture.active = previous;

        Color[] pixels = Downsample(readback.GetPixels(), width);

        commands.Release();
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(readback);
        temporaryMaterials.ForEach(Object.DestroyImmediate);
        return pixels;
    }

    private static Material CreateCaptureMaterial(Shader shader, Material source)
    {
        Material material = new Material(shader);
        material.SetTexture("_MainTex", source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null);
        material.SetColor("_Color", source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
        // Bark has no cutoff: its alpha channel must not clip anything.
        bool isCutout = source.shader.name.Contains("Leaves");
        material.SetFloat("_Cutoff", isCutout ? source.GetFloat("_Cutoff") : -1f);
        material.SetFloat("_BaseLight", source.HasProperty("_BaseLight") ? source.GetFloat("_BaseLight") : 0.35f);
        material.SetFloat("_AO", source.HasProperty("_AO") ? source.GetFloat("_AO") : 2.4f);
        material.SetFloat("_Brightness", source.HasProperty("_Brightness") ? source.GetFloat("_Brightness") : 1f);
        return material;
    }

    private static Color[] Downsample(Color[] source, int sourceWidth)
    {
        int width = CellWidth * 2;
        Color[] result = new Color[width * CellHeight];
        for (int y = 0; y < CellHeight; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector3 color = Vector3.zero;
                int covered = 0;
                for (int sy = 0; sy < SuperSampling; sy++)
                {
                    for (int sx = 0; sx < SuperSampling; sx++)
                    {
                        Color sample = source[(y * SuperSampling + sy) * sourceWidth + x * SuperSampling + sx];
                        if (sample.a > 0.5f)
                        {
                            color += new Vector3(sample.r, sample.g, sample.b);
                            covered++;
                        }
                    }
                }

                if (covered > 0)
                {
                    color /= covered;
                }

                result[y * width + x] = new Color(color.x, color.y, color.z,
                    (float)covered / (SuperSampling * SuperSampling));
            }
        }

        Dilate(result, width);
        return result;
    }

    // Spreads the leaf colors into the transparent pixels so mipmaps do not get dark fringes.
    private static void Dilate(Color[] pixels, int width)
    {
        bool[] filled = new bool[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            filled[i] = pixels[i].a > 0f;
        }

        int[] offsets = { -1, 1, -width, width };
        for (int pass = 0; pass < DilationPasses; pass++)
        {
            bool[] next = (bool[])filled.Clone();
            for (int i = 0; i < pixels.Length; i++)
            {
                if (filled[i])
                {
                    continue;
                }

                foreach (int offset in offsets)
                {
                    int neighbor = i + offset;
                    if (neighbor < 0 || neighbor >= pixels.Length || !filled[neighbor])
                    {
                        continue;
                    }

                    pixels[i] = new Color(pixels[neighbor].r, pixels[neighbor].g, pixels[neighbor].b, 0f);
                    next[i] = true;
                    break;
                }
            }

            filled = next;
        }
    }

    private static Texture2D SaveAtlas(Color[] pixels, string path)
    {
        Texture2D texture = new Texture2D(CellWidth * 2, CellHeight, TextureFormat.RGBA32, false);
        texture.SetPixels(pixels);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = true;
        importer.mipMapsPreserveCoverage = true;
        importer.alphaTestReferenceValue = 0.5f;
        importer.maxTextureSize = 512;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Mesh BuildCrossMesh(float halfWidth, float minY, float maxY)
    {
        Vector3[] vertices = new Vector3[8];
        Vector2[] uvs = new Vector2[8];
        int[] triangles = new int[12];
        for (int view = 0; view < 2; view++)
        {
            // Same horizontal axis as the right vector of the capture camera.
            Vector3 right = Quaternion.Euler(0f, view * 90f, 0f) * Vector3.right * halfWidth;
            int v = view * 4;
            vertices[v] = -right + Vector3.up * minY;
            vertices[v + 1] = -right + Vector3.up * maxY;
            vertices[v + 2] = right + Vector3.up * maxY;
            vertices[v + 3] = right + Vector3.up * minY;

            float left = view * 0.5f;
            uvs[v] = new Vector2(left, 0f);
            uvs[v + 1] = new Vector2(left, 1f);
            uvs[v + 2] = new Vector2(left + 0.5f, 1f);
            uvs[v + 3] = new Vector2(left + 0.5f, 0f);

            int[] quad = { v, v + 1, v + 2, v, v + 2, v + 3 };
            quad.CopyTo(triangles, view * 6);
        }

        Mesh mesh = new Mesh { vertices = vertices, uv = uvs, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Overwrites an existing asset in place so references survive a second run.
    private static T SaveAsset<T>(T asset, string path) where T : Object
    {
        asset.name = Path.GetFileNameWithoutExtension(path);
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        EditorUtility.CopySerialized(asset, existing);
        Object.DestroyImmediate(asset);
        return existing;
    }

    private static string SavePrefab(GameObject source, List<TreePart> parts, Mesh mesh, Material material,
        string path)
    {
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(path)) { layer = source.layer };

        Renderer[] fullRenderers = new Renderer[parts.Count];
        for (int i = 0; i < parts.Count; i++)
        {
            TreePart part = parts[i];
            MeshRenderer renderer = CreateChild(root, $"LOD0_{i}", part.Mesh, part.Materials);
            renderer.transform.localPosition = part.Matrix.GetColumn(3);
            renderer.transform.localRotation = part.Matrix.rotation;
            renderer.transform.localScale = part.Matrix.lossyScale;
            renderer.shadowCastingMode = part.Source.shadowCastingMode;
            fullRenderers[i] = renderer;
        }

        MeshRenderer billboard = CreateChild(root, "LOD1_Billboard", mesh, new[] { material });
        billboard.shadowCastingMode = ShadowCastingMode.Off;
        billboard.receiveShadows = false;

        LODGroup lodGroup = root.AddComponent<LODGroup>();
        LOD[] lods =
        {
            new LOD(0.5f, fullRenderers),
            new LOD(CullScreenHeight, new Renderer[] { billboard })
        };
        lodGroup.SetLODs(lods);
        lodGroup.RecalculateBounds();

        // The threshold depends on the group size, which is only known after RecalculateBounds.
        lods[0].screenRelativeTransitionHeight = GetScreenHeightAtDistance(lodGroup.size, BillboardDistance);
        lodGroup.SetLODs(lods);
        Debug.Log($"Tree billboards: '{source.name}' LOD0 threshold {lods[0].screenRelativeTransitionHeight:P1} "
            + $"({BillboardDistance} m, LOD Bias {QualitySettings.lodBias}).");

        foreach (Collider collider in source.GetComponents<Collider>())
        {
            ComponentUtility.CopyComponent(collider);
            ComponentUtility.PasteComponentAsNew(root);
        }

        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return path;
    }

    // Fraction of the screen height covered by an object of this size, as the LODGroup measures it.
    private static float GetScreenHeightAtDistance(float size, float distance)
    {
        float viewHeight = 2f * distance * Mathf.Tan(CameraFieldOfView * 0.5f * Mathf.Deg2Rad);
        return Mathf.Clamp(size * QualitySettings.lodBias / viewHeight, CullScreenHeight * 2f, 0.95f);
    }

    private static MeshRenderer CreateChild(GameObject root, string name, Mesh mesh, Material[] materials)
    {
        GameObject child = new GameObject(name) { layer = root.layer };
        child.transform.SetParent(root.transform, false);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        return renderer;
    }
}
