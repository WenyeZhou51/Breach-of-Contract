using UnityEngine;

/// <summary>
/// One-shot and looping SFX for presentation. Hosts own an AudioSource;
/// this does not store world state.
/// </summary>
public static class PresentationAudio
{
    public static void Play(Component host, AudioClip clip)
    {
        if (host == null || !IsPlayable(clip))
        {
            return;
        }

        OneShotSource(host.gameObject).PlayOneShot(clip);
    }

    public static void SetLooping(Component host, AudioClip clip, bool playing)
    {
        if (host == null)
        {
            return;
        }

        AudioSource source = LoopSource(host.gameObject);
        if (!playing || !IsPlayable(clip))
        {
            source.Stop();
            source.clip = null;
            return;
        }

        if (source.isPlaying && source.clip == clip)
        {
            return;
        }

        source.clip = clip;
        source.loop = true;
        source.Play();
    }

    private static bool IsPlayable(AudioClip clip)
    {
        return !ReferenceEquals(clip, null);
    }

    private static AudioSource OneShotSource(GameObject host)
    {
        AudioSource[] sources = host.GetComponents<AudioSource>();
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null && !sources[i].loop)
            {
                return sources[i];
            }
        }

        return CreateSource(host, looping: false);
    }

    private static AudioSource LoopSource(GameObject host)
    {
        AudioSource[] sources = host.GetComponents<AudioSource>();
        for (int i = 0; i < sources.Length; i++)
        {
            if (sources[i] != null && sources[i].loop)
            {
                return sources[i];
            }
        }

        return CreateSource(host, looping: true);
    }

    private static AudioSource CreateSource(GameObject host, bool looping)
    {
        AudioSource source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = looping;
        return source;
    }
}
