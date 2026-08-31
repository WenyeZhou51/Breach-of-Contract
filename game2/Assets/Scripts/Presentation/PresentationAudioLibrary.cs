using UnityEngine;

/// <summary>
/// Authored SFX clips. Visualisers and views play these; they never mutate sim.
/// </summary>
[CreateAssetMenu(fileName = "PresentationAudioLibrary", menuName = "Libraries/PresentationAudioLibrary")]
public class PresentationAudioLibrary : ScriptableObject
{
    [Header("Combat")]
    public AudioClip Shoot;
    public AudioClip Kick;
    public AudioClip Run;
    public AudioClip Explode;

    [Header("Cybercity")]
    public AudioClip MoneyCollect;
    public AudioClip MoneySpent;
}
