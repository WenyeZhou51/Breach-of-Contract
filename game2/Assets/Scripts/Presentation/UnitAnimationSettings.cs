using UnityEngine;

/// <summary>
/// Per-team presentation timings and optional clip overrides for Mixamo unit
/// playback. Assigned on Visualiser so player and enemy can be tuned separately
/// in the inspector and pick up changes while playing.
/// </summary>
[System.Serializable]
public sealed class UnitAnimationSettings
{
    [Header("Clips (leave empty to use the Mixamo defaults)")]
    public AnimationClip idle;
    public AnimationClip walk;
    public AnimationClip shoot;
    public AnimationClip hunker;
    public AnimationClip hit;
    public AnimationClip death;
    public AnimationClip kick;
    public AnimationClip throwClip;
    public AnimationClip grapple;
    public AnimationClip melee;

    [Header("Locomotion")]
    [Range(0.4f, 20f)]
    [Tooltip("World-space travel speed while the unit steps between tiles.")]
    public float moveSpeed = 7.15f;

    [Range(0.1f, 4f)]
    [Tooltip("Playback rate of the walk/run clip. Raise with move speed so feet do not slide.")]
    public float walkPlaybackSpeed = 1f;

    [Range(0.1f, 4f)] public float idlePlaybackSpeed = 1f;

    [Range(0.04f, 0.6f)] public float locomotionFadeSeconds = 0.14f;

    [Header("Take damage")]
    [Range(0f, 2f)]
    [Tooltip("Extra wait after the impact moment before the hit clip plays.")]
    public float hitDelaySeconds = 0f;

    [Range(0.1f, 4f)]
    [Tooltip("Playback rate of the hit/flinch clip.")]
    public float hitPlaybackSpeed = 1f;

    [Range(0f, 2f)]
    [Tooltip("How long popups and health pips wait so they land with the hit, not the simulation.")]
    public float impactFeedbackDelaySeconds = 0.4f;

    [Header("Shoot")]
    [Range(0f, 2f)]
    [Tooltip("Time from the shoot clip starting until the first round leaves the barrel.")]
    public float shootWindupSeconds = 0.25f;

    [Range(0.1f, 4f)] public float shootPlaybackSpeed = 1f;

    [Header("Death")]
    [Range(0.1f, 4f)] public float deathPlaybackSpeed = 1f;

    [Range(0f, 3f)]
    [Tooltip("Wait after a lethal hit before ragdoll so the hit clip is not eaten.")]
    public float ragdollDelaySeconds = 0.5f;

    [Range(0.1f, 5f)] public float ragdollSeconds = 1f;

    [Header("Other actions")]
    [Range(0.1f, 4f)] public float kickPlaybackSpeed = 1f;
    [Range(0.1f, 4f)] public float throwPlaybackSpeed = 1f;
    [Range(0.1f, 4f)] public float grapplePlaybackSpeed = 1f;
    [Range(0.1f, 4f)] public float meleePlaybackSpeed = 1f;
    [Range(0.1f, 4f)] public float hunkerPlaybackSpeed = 1f;

    [Range(0f, 2f)]
    [Tooltip("Time from the kick clip starting until knockback, hit, and leftover damage land.")]
    public float kickWindupSeconds = 0.2f;

    [Range(0f, 2f)]
    [Tooltip("Time from the grapple clip starting until the pull lands.")]
    public float grappleWindupSeconds = 0.2f;

    [Range(0f, 2f)]
    [Tooltip("Time from the throw clip starting until the grenade leaves the hand.")]
    public float throwWindupSeconds = 0.2f;

    [Range(0.1f, 1.5f)]
    [Tooltip("Flight time of the grenade arc after it leaves the hand.")]
    public float throwArcSeconds = 0.38f;

    [Range(0f, 2f)]
    [Tooltip("Time from the melee clip starting until the hit lands.")]
    public float meleeWindupSeconds = 0.2f;

    [Range(0.04f, 0.6f)] public float actionFadeSeconds = 0.08f;

    [Range(0.1f, 2f)]
    [Tooltip("Short action clips are stretched to at least this length.")]
    public float minActionSeconds = 0.4f;

    public static UnitAnimationSettings CreatePlayer()
    {
        return new UnitAnimationSettings
        {
            moveSpeed = 7.15f
        };
    }

    public static UnitAnimationSettings CreateEnemy()
    {
        return new UnitAnimationSettings
        {
            moveSpeed = 5.46f,
            meleeWindupSeconds = 0.1f
        };
    }

    public UnitAnimationDriver.Clips ResolveClips(UnitAnimationDriver.Clips loaded)
    {
        return new UnitAnimationDriver.Clips
        {
            Idle = idle != null ? idle : loaded.Idle,
            Walk = walk != null ? walk : loaded.Walk,
            Shoot = shoot != null ? shoot : loaded.Shoot,
            Hunker = hunker != null ? hunker : loaded.Hunker,
            Hit = hit != null ? hit : loaded.Hit,
            Death = death != null ? death : loaded.Death,
            Kick = kick != null ? kick : loaded.Kick,
            Throw = throwClip != null ? throwClip : loaded.Throw,
            Grapple = grapple != null ? grapple : loaded.Grapple,
            Melee = melee != null ? melee : loaded.Melee
        };
    }
}
