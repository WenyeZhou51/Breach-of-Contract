#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity must generate AudioImporter metas itself. After it does, bind the
/// imported clips onto PresentationAudioLibrary so play mode has real AudioClips.
/// </summary>
public class PresentationAudioAssigner : AssetPostprocessor
{
    private const string LibraryPath = "Assets/Audio/presentationAudio.asset";
    private const string Folder = "Assets/Audio/";

    private static bool assigning;

    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (assigning)
        {
            return;
        }

        if (!ContainsAudioFolder(importedAssets) &&
            !ContainsAudioFolder(movedAssets))
        {
            return;
        }

        AssignLibrary();
    }

    [MenuItem("Breach of Contract/Assign Presentation Audio")]
    public static void AssignLibrary()
    {
        if (assigning)
        {
            return;
        }

        assigning = true;
        try
        {
            AssignLibraryUnchecked();
        }
        finally
        {
            assigning = false;
        }
    }

    private static void AssignLibraryUnchecked()
    {
        PresentationAudioLibrary library =
            AssetDatabase.LoadAssetAtPath<PresentationAudioLibrary>(LibraryPath);
        if (library == null)
        {
            return;
        }

        AudioClip shoot = Load("shooting.wav");
        AudioClip kick = Load("The boot.mp3");
        AudioClip run = Load("run.wav");
        AudioClip explode = Load("explosive barrel explode.mp3");
        AudioClip collect = Load("money collect.mp3");
        AudioClip spent = Load("Money spent.mp3");

        if (library.Shoot == shoot &&
            library.Kick == kick &&
            library.Run == run &&
            library.Explode == explode &&
            library.MoneyCollect == collect &&
            library.MoneySpent == spent)
        {
            return;
        }

        library.Shoot = shoot;
        library.Kick = kick;
        library.Run = run;
        library.Explode = explode;
        library.MoneyCollect = collect;
        library.MoneySpent = spent;
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssetIfDirty(library);
    }

    private static AudioClip Load(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + fileName);
    }

    private static bool ContainsAudioFolder(string[] paths)
    {
        if (paths == null)
        {
            return false;
        }

        for (int i = 0; i < paths.Length; i++)
        {
            if (!string.IsNullOrEmpty(paths[i]) && paths[i].StartsWith(Folder))
            {
                return true;
            }
        }

        return false;
    }
}
#endif
