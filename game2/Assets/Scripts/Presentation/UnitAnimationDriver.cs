using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class UnitAnimationDriver : MonoBehaviour
{
    public struct Clips
    {
        public AnimationClip Idle;
        public AnimationClip Walk;
        public AnimationClip Shoot;
        public AnimationClip Hunker;
        public AnimationClip Hit;
        public AnimationClip Death;
        public AnimationClip Kick;
        public AnimationClip Throw;
        public AnimationClip Grapple;
        public AnimationClip Melee;
    }

    private Animator animator;
    private UnitAnimationSettings settings;
    private Transform hipBone;
    private Transform pivot;
    private Vector3 restLocalPosition;
    private Quaternion restLocalRotation;
    private Clips clips;
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private readonly AnimationClipPlayable[] slots = new AnimationClipPlayable[2];
    private int activeSlot;
    private float fade = 1f;
    private float fadeDuration = 0.14f;
    private bool graphReady;

    private bool moving;
    private bool hunkered;
    private bool dead;
    private bool actionPlaying;
    private bool holdPose;
    private AnimationClip currentClip;
    private bool currentLoops;
    private double currentClipLength;

    public void Configure(Animator animator, Clips clips, UnitAnimationSettings settings)
    {
        this.animator = animator;
        this.clips = clips;
        this.settings = settings;
        if (this.animator != null)
        {
            this.animator.applyRootMotion = false;
            this.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            this.animator.runtimeAnimatorController = null;
            this.animator.fireEvents = false;
            restLocalPosition = this.animator.transform.localPosition;
            restLocalRotation = this.animator.transform.localRotation;
            pivot = this.animator.transform.parent != null
                ? this.animator.transform.parent
                : this.animator.transform;
            hipBone = FindBone(this.animator.transform, "Hips");
            if (hipBone == null)
            {
                hipBone = FindBone(this.animator.transform, "Hip");
            }
        }

        EnsureGraph();
        Play(clips.Idle, true, 0f);
        if (graph.IsValid())
        {
            graph.Evaluate(0f);
        }
    }

    public void SetMoving(bool value)
    {
        if (moving == value)
        {
            return;
        }

        moving = value;
        if (dead || actionPlaying)
        {
            return;
        }

        RefreshLocomotion();
    }

    public void SetHunkered(bool value)
    {
        hunkered = value;
        if (dead || actionPlaying)
        {
            return;
        }

        RefreshLocomotion();
    }

    public void PlayShoot()
    {
        PlayAction(clips.Shoot);
    }

    public void PlayHit()
    {
        if (dead)
        {
            return;
        }

        PlayAction(clips.Hit);
    }

    public void PlayKick()
    {
        PlayAction(clips.Kick != null ? clips.Kick : clips.Hit);
    }

    public void PlayThrow()
    {
        PlayAction(clips.Throw != null ? clips.Throw : clips.Shoot);
    }

    public void PlayGrapple()
    {
        PlayAction(clips.Grapple);
    }

    public void PlayMelee()
    {
        PlayAction(clips.Melee != null ? clips.Melee : clips.Kick);
    }

    public void PlayDeath()
    {
        dead = true;
        actionPlaying = false;
        holdPose = false;
        Play(clips.Death != null ? clips.Death : clips.Hit, false, ActionFadeSeconds);
    }

    private void RefreshLocomotion()
    {
        if (dead)
        {
            return;
        }

        if (moving)
        {
            Play(clips.Walk != null ? clips.Walk : clips.Idle, true, LocomotionFadeSeconds);
            return;
        }

        if (hunkered && clips.Hunker != null)
        {
            Play(clips.Hunker, false, LocomotionFadeSeconds);
            actionPlaying = true;
            return;
        }

        Play(clips.Idle, true, LocomotionFadeSeconds);
    }

    private void PlayAction(AnimationClip clip)
    {
        if (clip == null || dead)
        {
            return;
        }

        holdPose = false;
        actionPlaying = true;
        Play(clip, false, ActionFadeSeconds);
    }

    private void Play(AnimationClip clip, bool loop, float crossFade)
    {
        if (clip == null)
        {
            return;
        }

        if (clip == currentClip && graphReady && slots[activeSlot].IsValid())
        {
            return;
        }

        EnsureGraph();
        int next = graphReady ? 1 - activeSlot : 0;
        DestroySlot(next);

        AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(false);
        playable.SetTime(0.0);
        playable.SetSpeed(PlaybackSpeed(clip, loop, holdPose: false));
        currentClipLength = clip.length > 0.001f ? clip.length : 1.0 / 30.0;
        if (loop)
        {
            playable.SetDuration(double.PositiveInfinity);
        }
        else
        {
            playable.SetDuration(currentClipLength);
        }
        mixer.ConnectInput(next, playable, 0, 0f);
        slots[next] = playable;

        if (!graphReady || crossFade <= 0f || !slots[activeSlot].IsValid())
        {
            mixer.SetInputWeight(next, 1f);
            if (next != activeSlot)
            {
                mixer.SetInputWeight(activeSlot, 0f);
                DestroySlot(activeSlot);
            }

            fade = 1f;
        }
        else
        {
            mixer.SetInputWeight(next, 0f);
            mixer.SetInputWeight(activeSlot, 1f);
            fade = 0f;
            fadeDuration = Mathf.Max(0.04f, crossFade);
        }

        activeSlot = next;
        currentClip = clip;
        currentLoops = loop;
        holdPose = false;
        graphReady = true;
        if (!graph.IsPlaying())
        {
            graph.Play();
        }
    }

    private float LocomotionFadeSeconds =>
        settings != null ? Mathf.Max(0.04f, settings.locomotionFadeSeconds) : 0.14f;

    private float ActionFadeSeconds =>
        settings != null ? Mathf.Max(0.04f, settings.actionFadeSeconds) : 0.08f;

    private float MinActionSeconds =>
        settings != null ? Mathf.Max(0.1f, settings.minActionSeconds) : 0.4f;

    private float PlaybackSpeed(AnimationClip clip, bool loop, bool holdPose)
    {
        if (holdPose || clip == null)
        {
            return 0f;
        }

        float speed = SpeedFor(clip);
        if (loop)
        {
            return speed;
        }

        float length = clip.length;
        float minSeconds = MinActionSeconds;
        if (length > 0.001f && length < minSeconds)
        {
            return (length / minSeconds) * speed;
        }

        return speed;
    }

    private float SpeedFor(AnimationClip clip)
    {
        if (settings == null || clip == null)
        {
            return 1f;
        }

        if (clip == clips.Walk)
        {
            return settings.walkPlaybackSpeed;
        }

        if (clip == clips.Idle)
        {
            return settings.idlePlaybackSpeed;
        }

        if (clip == clips.Hit)
        {
            return settings.hitPlaybackSpeed;
        }

        if (clip == clips.Shoot)
        {
            return settings.shootPlaybackSpeed;
        }

        if (clip == clips.Death)
        {
            return settings.deathPlaybackSpeed;
        }

        if (clip == clips.Kick)
        {
            return settings.kickPlaybackSpeed;
        }

        if (clip == clips.Throw)
        {
            return settings.throwPlaybackSpeed;
        }

        if (clip == clips.Grapple)
        {
            return settings.grapplePlaybackSpeed;
        }

        if (clip == clips.Melee)
        {
            return settings.meleePlaybackSpeed;
        }

        if (clip == clips.Hunker)
        {
            return settings.hunkerPlaybackSpeed;
        }

        return 1f;
    }

    private void Update()
    {
        if (!graph.IsValid())
        {
            return;
        }

        if (fade < 1f && mixer.IsValid())
        {
            fade = Mathf.MoveTowards(fade, 1f, Time.deltaTime / fadeDuration);
            int from = 1 - activeSlot;
            mixer.SetInputWeight(activeSlot, fade);
            mixer.SetInputWeight(from, 1f - fade);
            if (fade >= 1f)
            {
                DestroySlot(from);
            }
        }

        if (slots[activeSlot].IsValid())
        {
            ApplyLiveSpeed();
            AdvanceClipTime();
        }

        graph.Evaluate(Time.deltaTime);
    }

    private void ApplyLiveSpeed()
    {
        AnimationClipPlayable current = slots[activeSlot];
        float desired = PlaybackSpeed(currentClip, currentLoops, holdPose);
        if (!Mathf.Approximately((float)current.GetSpeed(), desired))
        {
            current.SetSpeed(desired);
        }
    }

    private void AdvanceClipTime()
    {
        AnimationClipPlayable current = slots[activeSlot];
        double time = current.GetTime();
        if (currentLoops)
        {
            if (currentClipLength > 0.0001 && time >= currentClipLength)
            {
                current.SetTime(time % currentClipLength);
            }

            return;
        }

        if (holdPose || currentClipLength <= 0.0001 || current.GetSpeed() <= 0.0)
        {
            return;
        }

        if (time + 0.0001 < currentClipLength)
        {
            return;
        }

        FinishNonLoopingClip(current, currentClipLength);
    }

    private void FinishNonLoopingClip(AnimationClipPlayable current, double duration)
    {
        current.SetTime(Mathf.Max(0f, (float)duration - 1f / 60f));
        current.SetSpeed(0f);

        if (dead)
        {
            holdPose = true;
            return;
        }

        if (hunkered && currentClip == clips.Hunker)
        {
            holdPose = true;
            actionPlaying = false;
            return;
        }

        if (!actionPlaying)
        {
            return;
        }

        actionPlaying = false;
        RefreshLocomotion();
    }

    private void LateUpdate()
    {
        StabilizeInPlace();
    }

    private void StabilizeInPlace()
    {
        if (animator == null)
        {
            return;
        }

        animator.transform.localRotation = restLocalRotation;

        if (hipBone != null && pivot != null)
        {
            Vector3 hip = hipBone.position;
            Vector3 origin = pivot.position;
            animator.transform.position -= new Vector3(hip.x - origin.x, 0f, hip.z - origin.z);
            return;
        }

        Vector3 local = animator.transform.localPosition;
        animator.transform.localPosition = new Vector3(restLocalPosition.x, local.y, restLocalPosition.z);
    }

    private void DestroySlot(int index)
    {
        if (!mixer.IsValid())
        {
            return;
        }

        if (mixer.GetInputCount() > index && mixer.GetInput(index).IsValid())
        {
            mixer.DisconnectInput(index);
            mixer.SetInputWeight(index, 0f);
        }

        if (slots[index].IsValid())
        {
            slots[index].Destroy();
        }
    }

    private void EnsureGraph()
    {
        if (graph.IsValid())
        {
            return;
        }

        graph = PlayableGraph.Create("UnitAnimation");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, 2);
        mixer.SetInputWeight(0, 1f);
        mixer.SetInputWeight(1, 0f);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Anim", animator);
        output.SetSourcePlayable(mixer);
    }

    private void OnEnable()
    {
        if (graph.IsValid())
        {
            graph.Play();
            graph.Evaluate(0f);
        }
    }

    private void OnDisable()
    {
        if (graph.IsValid())
        {
            graph.Stop();
        }
    }

    private void OnDestroy()
    {
        if (graph.IsValid())
        {
            graph.Destroy();
        }
    }

    private static Transform FindBone(Transform root, string name)
    {
        if (root.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return root;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindBone(root.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
