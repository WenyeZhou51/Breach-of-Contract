using UnityEngine;

public static class UnitPresentationAssets
{
    private const string PlayerFolder = "Assets/Anim/Player Unit Anim/";
    private const string EnemyFolder = "Assets/Anim/Enemy Anim/";

    public static GameObject LoadModel(Team team)
    {
        string path = team == Team.Player
            ? PlayerFolder + "Player T pose.fbx"
            : EnemyFolder + "Enemy T pose.fbx";
        return LoadModelAt(path);
    }

    public static UnitAnimationDriver.Clips LoadClips(Team team)
    {
        if (team == Team.Player)
        {
            return new UnitAnimationDriver.Clips
            {
                Idle = LoadClip(PlayerFolder + "Rifle Idle.fbx"),
                Walk = LoadClip(PlayerFolder + "Rifle Run.fbx"),
                Shoot = LoadClip(PlayerFolder + "Firing Rifle.fbx"),
                Hunker = LoadClip(PlayerFolder + "Hunker down.fbx"),
                Hit = LoadClip(PlayerFolder + "Hit.fbx"),
                Death = LoadClip(PlayerFolder + "Death.fbx"),
                Kick = LoadClip(PlayerFolder + "The boot.fbx"),
                Throw = LoadClip(PlayerFolder + "Toss Grenade.fbx"),
                Grapple = LoadClip(PlayerFolder + "Grapple.fbx")
            };
        }

        return new UnitAnimationDriver.Clips
        {
            Idle = LoadClip(EnemyFolder + "Idle.fbx"),
            Walk = LoadClip(EnemyFolder + "Run.fbx"),
            Shoot = LoadClip(EnemyFolder + "Firing Rifle.fbx"),
            Hit = LoadClip(EnemyFolder + "Hit.fbx"),
            Death = LoadClip(EnemyFolder + "Death.fbx"),
            Melee = LoadClip(EnemyFolder + "Melee.fbx")
        };
    }

    private static GameObject LoadModelAt(string path)
    {
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
        return null;
#endif
    }

    private static AnimationClip LoadClip(string path)
    {
#if UNITY_EDITOR
        Object[] assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets == null)
        {
            return null;
        }

        AnimationClip found = null;
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                if (found == null || clip.length > found.length)
                {
                    found = clip;
                }
            }
        }

        return found;
#else
        return null;
#endif
    }
}
