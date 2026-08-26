#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class MixamoModelProcessor : AssetPostprocessor
{
    // Bumping this forces Unity to reimport Assets/Anim models so their
    // materials are rebuilt against the active render pipeline (URP).
    public override uint GetVersion()
    {
        return 3;
    }

    private static readonly System.Collections.Generic.List<string> pendingExtraction =
        new System.Collections.Generic.List<string>();

    /// <summary>
    /// Mixamo FBXs ship their skin textures embedded. Unity does not surface
    /// them automatically, so extract them next to the model once; extraction
    /// remaps the FBX materials to the extracted textures.
    /// </summary>
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        bool scheduled = false;
        for (int i = 0; i < importedAssets.Length; i++)
        {
            string path = importedAssets[i].Replace('\\', '/');
            if (!IsMixamoAsset(path) ||
                !path.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ||
                !IsTPose(path))
            {
                continue;
            }

            if (AssetDatabase.IsValidFolder(TexturesFolderFor(path)) || pendingExtraction.Contains(path))
            {
                continue;
            }

            pendingExtraction.Add(path);
            scheduled = true;
        }

        if (scheduled)
        {
            EditorApplication.delayCall += ExtractPendingTextures;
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
                    System.IO.Path.GetDirectoryName(modelPath).Replace('\\', '/'),
                    System.IO.Path.GetFileName(folder));
            }

            bool extracted = importer.ExtractTextures(folder);
            if (extracted)
            {
                AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
                Debug.Log($"Extracted embedded textures from {modelPath} into {folder}.");
            }
            else
            {
                Debug.LogWarning(
                    $"{modelPath} contains no embedded textures. The model will render " +
                    "with plain colours until textured source art is provided " +
                    "(re-download from Mixamo 'with skin', or drop textures into " +
                    $"{folder} and assign them on the FBX materials).");
            }
        }

        pendingExtraction.Clear();
        AssetDatabase.Refresh();
    }

    private static string TexturesFolderFor(string modelPath)
    {
        string directory = System.IO.Path.GetDirectoryName(modelPath).Replace('\\', '/');
        string name = System.IO.Path.GetFileNameWithoutExtension(modelPath);
        return directory + "/" + name + " Textures";
    }

    private static bool IsMixamoAsset(string assetPath)
    {
        string path = assetPath.Replace('\\', '/');
        return path.IndexOf("Assets/Anim/", System.StringComparison.OrdinalIgnoreCase) >= 0;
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
        if (!IsMixamoAsset(assetPath) || material == null)
        {
            return;
        }

        // FBX materials imported while the built-in pipeline was active use the
        // Standard shader, which renders magenta under URP. Rebuild them as URP
        // Lit while keeping the embedded diffuse texture and colour.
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

        // If the material still has no diffuse map, hook up a texture extracted
        // from this FBX (see ExtractPendingTextures) so the skin renders.
        if (material.GetTexture("_BaseMap") == null)
        {
            Texture2D extracted = FindExtractedTexture(assetPath, material.name);
            if (extracted != null)
            {
                material.SetTexture("_BaseMap", extracted);
            }
        }
    }

    private static Texture2D FindExtractedTexture(string modelPath, string materialName)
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
        int bestScore = -1;
        for (int i = 0; i < guids.Length; i++)
        {
            string texturePath = AssetDatabase.GUIDToAssetPath(guids[i]);
            string textureName = System.IO.Path.GetFileNameWithoutExtension(texturePath);
            int score = ScoreDiffuseCandidate(textureName, materialName);
            if (score > bestScore)
            {
                bestScore = score;
                bestPath = texturePath;
            }
        }

        return bestPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(bestPath) : null;
    }

    private static int ScoreDiffuseCandidate(string textureName, string materialName)
    {
        int score = 0;
        if (!string.IsNullOrEmpty(materialName) &&
            textureName.IndexOf(materialName, System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            score += 4;
        }

        string[] diffuseHints = { "diffuse", "albedo", "basecolor", "base_color", "_d" };
        for (int i = 0; i < diffuseHints.Length; i++)
        {
            if (textureName.IndexOf(diffuseHints[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                score += 2;
                break;
            }
        }

        string[] nonDiffuseHints = { "normal", "_n", "specular", "spec", "gloss", "metal", "rough", "occlusion", "emissive" };
        for (int i = 0; i < nonDiffuseHints.Length; i++)
        {
            if (textureName.IndexOf(nonDiffuseHints[i], System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                score -= 3;
                break;
            }
        }

        return score;
    }

    private static bool IsTPose(string path)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        return name.IndexOf("T pose", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("T-pose", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsLoopingClip(string path)
    {
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        return name.IndexOf("Idle", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Walk", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               name.IndexOf("Run", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
#endif
