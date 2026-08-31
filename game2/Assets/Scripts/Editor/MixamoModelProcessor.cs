#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class MixamoModelProcessor : AssetPostprocessor
{
    // Bumping this reimports Assets/Anim models so URP materials pick up
    // extracted skin maps after the texture folder exists.
    public override uint GetVersion()
    {
        return 4;
    }

    private static readonly List<string> pendingExtraction = new List<string>();
    private static readonly HashSet<string> forcedThisSession = new HashSet<string>();
    private static bool ensureScheduled;
    private static bool ensuring;

    private enum TextureRole
    {
        Diffuse,
        Normal
    }

    /// <summary>
    /// Mixamo FBXs ship skin textures embedded. Unity does not assign them on
    /// import, so extract them next to the T-pose, force 3D importer settings
    /// (the project defaults to Sprite), then reimport the model so
    /// OnPostprocessMaterial can bind the maps.
    /// </summary>
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (ensuring || ensureScheduled)
        {
            return;
        }

        bool sawTPose = false;
        for (int i = 0; i < importedAssets.Length; i++)
        {
            string path = importedAssets[i].Replace('\\', '/');
            if (!IsMixamoAsset(path) ||
                !path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ||
                !IsTPose(path))
            {
                continue;
            }

            sawTPose = true;
            if (!pendingExtraction.Contains(path) &&
                !DirectoryHasPngs(TexturesFolderFor(path)))
            {
                pendingExtraction.Add(path);
            }
        }

        if (!sawTPose)
        {
            return;
        }

        ensureScheduled = true;
        EditorApplication.delayCall += EnsureMixamoSkins;
    }

    private static void EnsureMixamoSkins()
    {
        ensureScheduled = false;
        ensuring = true;
        try
        {
            ExtractPendingTextures();

            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Anim" });
            for (int i = 0; i < modelGuids.Length; i++)
            {
                string modelPath = AssetDatabase.GUIDToAssetPath(modelGuids[i]).Replace('\\', '/');
                if (!IsTPose(modelPath))
                {
                    continue;
                }

                string folder = TexturesFolderFor(modelPath);
                ImportAndFixTextures(folder);
                if (forcedThisSession.Add(modelPath))
                {
                    AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
                }
            }
        }
        finally
        {
            ensuring = false;
        }
    }

    private static void ExtractPendingTextures()
    {
        for (int i = 0; i < pendingExtraction.Count; i++)
        {
            string modelPath = pendingExtraction[i];
            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
            {
                continue;
            }

            string folder = TexturesFolderFor(modelPath);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(
                    Path.GetDirectoryName(modelPath).Replace('\\', '/'),
                    Path.GetFileName(folder));
            }

            bool extracted = importer.ExtractTextures(folder);
            if (extracted)
            {
                Debug.Log($"Extracted embedded textures from {modelPath} into {folder}.");
            }
            else if (!DirectoryHasPngs(folder))
            {
                Debug.LogWarning(
                    $"{modelPath} contains no embedded textures. The model will render " +
                    "with plain colours until textured source art is provided " +
                    "(re-download from Mixamo 'with skin', or drop textures into " +
                    $"{folder} and assign them on the FBX materials).");
            }
        }

        pendingExtraction.Clear();
    }

    private static void ImportAndFixTextures(string folder)
    {
        if (!AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string[] files = Directory.GetFiles(ToFullPath(folder), "*.png");
        for (int i = 0; i < files.Length; i++)
        {
            string assetPath = ToAssetPath(files[i]);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                continue;
            }

            if (ApplyDefault3DSettings(importer, Path.GetFileNameWithoutExtension(assetPath)))
            {
                importer.SaveAndReimport();
            }
        }
    }

    private void OnPreprocessTexture()
    {
        if (!IsMixamoTexture(assetPath))
        {
            return;
        }

        ApplyDefault3DSettings(
            (TextureImporter)assetImporter,
            Path.GetFileNameWithoutExtension(assetPath));
    }

    private static bool ApplyDefault3DSettings(TextureImporter importer, string textureName)
    {
        bool normal = IsNormalMapName(textureName);
        bool dataMap = IsDataMapName(textureName);
        TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool srgb = !normal && !dataMap;
        bool changed = importer.textureType != type ||
                       importer.mipmapEnabled != true ||
                       importer.sRGBTexture != srgb ||
                       importer.wrapMode != TextureWrapMode.Repeat ||
                       importer.npotScale != TextureImporterNPOTScale.ToNearest ||
                       importer.alphaIsTransparency;

        importer.textureType = type;
        importer.mipmapEnabled = true;
        importer.sRGBTexture = srgb;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.npotScale = TextureImporterNPOTScale.ToNearest;
        importer.alphaIsTransparency = false;
        importer.spriteImportMode = SpriteImportMode.None;
        if (normal)
        {
            importer.convertToNormalmap = false;
        }

        return changed;
    }

    private static string TexturesFolderFor(string modelPath)
    {
        string directory = Path.GetDirectoryName(modelPath).Replace('\\', '/');
        string name = Path.GetFileNameWithoutExtension(modelPath);
        return directory + "/" + name + " Textures";
    }

    private static bool DirectoryHasPngs(string folder)
    {
        string full = ToFullPath(folder);
        return Directory.Exists(full) && Directory.GetFiles(full, "*.png").Length > 0;
    }

    private static string ToFullPath(string assetPath)
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        return Path.Combine(project, assetPath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static string ToAssetPath(string fullPath)
    {
        string path = fullPath.Replace('\\', '/');
        int assets = path.IndexOf("/Assets/", System.StringComparison.OrdinalIgnoreCase);
        if (assets >= 0)
        {
            return path.Substring(assets + 1);
        }

        if (path.StartsWith("Assets/", System.StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        return path;
    }

    private static bool IsMixamoAsset(string assetPath)
    {
        string path = assetPath.Replace('\\', '/');
        return path.IndexOf("Assets/Anim/", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsMixamoTexture(string assetPath)
    {
        string path = assetPath.Replace('\\', '/');
        if (!IsMixamoAsset(path))
        {
            return false;
        }

        string directory = Path.GetDirectoryName(path).Replace('\\', '/');
        return directory.EndsWith(" Textures", System.StringComparison.OrdinalIgnoreCase);
    }

    private void OnPreprocessModel()
    {
        string path = assetPath.Replace('\\', '/');
        if (!IsMixamoAsset(path))
        {
            return;
        }

        ModelImporter importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = !IsTPose(path);
        importer.importCameras = false;
        importer.importLights = false;
        importer.importBlendShapes = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

        if (importer.importAnimation)
        {
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips != null)
            {
                bool loop = IsLoopingClip(path);
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].loopTime = loop;
                    clips[i].loopPose = loop;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = false;
                }

                importer.clipAnimations = clips;
            }
        }
    }

    private void OnPostprocessMaterial(Material material)
    {
        if (!IsMixamoAsset(assetPath) || material == null || !IsTPose(assetPath))
        {
            return;
        }

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            return;
        }

        if (material.shader != urpLit)
        {
            Texture existingMap = material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null
                ? material.GetTexture("_BaseMap")
                : material.mainTexture;
            Color baseColor = material.HasProperty("_BaseColor")
                ? material.GetColor("_BaseColor")
                : (material.HasProperty("_Color") ? material.color : Color.white);

            material.shader = urpLit;
            material.SetTexture("_BaseMap", existingMap);
            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Metallic", 0f);
        }

        if (material.GetTexture("_BaseMap") == null)
        {
            Texture2D diffuse = FindExtractedTexture(assetPath, material.name, TextureRole.Diffuse);
            if (diffuse != null)
            {
                material.SetTexture("_BaseMap", diffuse);
                material.SetColor("_BaseColor", Color.white);
            }
        }

        if (material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") == null)
        {
            Texture2D normal = FindExtractedTexture(assetPath, material.name, TextureRole.Normal);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
                if (material.HasProperty("_BumpScale"))
                {
                    material.SetFloat("_BumpScale", 1f);
                }
            }
        }
    }

    private static Texture2D FindExtractedTexture(string modelPath, string materialName, TextureRole role)
    {
        string folder = TexturesFolderFor(modelPath.Replace('\\', '/'));
        if (!AssetDatabase.IsValidFolder(folder))
        {
            return null;
        }

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        if (guids.Length == 0)
        {
            return null;
        }

        string bestPath = null;
        int bestScore = 0;
        for (int i = 0; i < guids.Length; i++)
        {
            string texturePath = AssetDatabase.GUIDToAssetPath(guids[i]);
            string textureName = Path.GetFileNameWithoutExtension(texturePath);
            int score = ScoreTextureCandidate(textureName, materialName, role);
            if (score > bestScore)
            {
                bestScore = score;
                bestPath = texturePath;
            }
        }

        return bestPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(bestPath) : null;
    }

    private static int ScoreTextureCandidate(string textureName, string materialName, TextureRole role)
    {
        bool normalName = IsNormalMapName(textureName);
        bool diffuseName = IsDiffuseMapName(textureName);
        if (role == TextureRole.Diffuse)
        {
            if (normalName || IsDataMapName(textureName))
            {
                return -10;
            }
        }
        else if (!normalName)
        {
            return -10;
        }

        int score = SharedNameScore(textureName, materialName);
        if (role == TextureRole.Diffuse && diffuseName)
        {
            score += 2;
        }

        if (role == TextureRole.Normal && normalName)
        {
            score += 2;
        }

        return score;
    }

    private static int SharedNameScore(string textureName, string materialName)
    {
        if (string.IsNullOrEmpty(materialName) || string.IsNullOrEmpty(textureName))
        {
            return 0;
        }

        int score = 0;
        string mat = materialName.ToLowerInvariant();
        string tex = textureName.ToLowerInvariant();
        if (mat.EndsWith("mat"))
        {
            mat = mat.Substring(0, mat.Length - 3);
        }

        string[] matParts = mat.Split('_');
        for (int i = 0; i < matParts.Length; i++)
        {
            if (matParts[i].Length >= 3 && tex.IndexOf(matParts[i], System.StringComparison.Ordinal) >= 0)
            {
                score += 3;
            }
        }

        string matAlnum = Alphanumeric(mat);
        string texAlnum = Alphanumeric(tex);
        int prefix = 0;
        int limit = matAlnum.Length < texAlnum.Length ? matAlnum.Length : texAlnum.Length;
        while (prefix < limit && matAlnum[prefix] == texAlnum[prefix])
        {
            prefix++;
        }

        if (prefix >= 4)
        {
            score += 3;
        }

        // Mixamo Ch35_body / body1 / body2 maps onto Ch35_1001 / 1002 / 1003.
        string last = matParts[matParts.Length - 1];
        int digitStart = last.Length;
        while (digitStart > 0 && char.IsDigit(last[digitStart - 1]))
        {
            digitStart--;
        }

        int slot = 0;
        if (digitStart > 0 && digitStart < last.Length)
        {
            int.TryParse(last.Substring(digitStart), out slot);
        }

        string slotHint = (1001 + slot).ToString();
        if (tex.IndexOf(slotHint, System.StringComparison.Ordinal) >= 0)
        {
            score += 6;
        }

        return score;
    }

    private static string Alphanumeric(string value)
    {
        char[] chars = new char[value.Length];
        int count = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsLetterOrDigit(value[i]))
            {
                chars[count++] = value[i];
            }
        }

        return new string(chars, 0, count);
    }

    private static bool IsDiffuseMapName(string textureName)
    {
        return ContainsAny(textureName, "diffuse", "albedo", "basecolor", "base_color");
    }

    private static bool IsNormalMapName(string textureName)
    {
        return ContainsAny(textureName, "normal");
    }

    private static bool IsDataMapName(string textureName)
    {
        return ContainsAny(textureName, "specular", "spec", "gloss", "metal", "rough", "occlusion", "emissive");
    }

    private static bool ContainsAny(string value, params string[] tokens)
    {
        for (int i = 0; i < tokens.Length; i++)
        {
            if (value.IndexOf(tokens[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTPose(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return name.IndexOf("T pose", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("T-pose", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsLoopingClip(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return name.IndexOf("Idle", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Walk", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Run", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
#endif
