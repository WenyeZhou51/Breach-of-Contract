using UnityEngine;

/// <summary>
/// Composition root for the Cybercity scene. Every service it needs already
/// exists on the persistent bootstrapper; this only builds the hub view.
/// </summary>
public class TownBootstrapper : MonoBehaviour
{
    [SerializeField] private TownHubView townHubView;

    private void Start()
    {
        PersistentBootstrapper persistent = PersistentBootstrapper.Instance;

        if (persistent == null)
        {
            Debug.LogError("Town scene loaded without a persistent bootstrapper. Start from Bootstrap.");
            return;
        }

        if (townHubView == null)
        {
            townHubView = gameObject.AddComponent<TownHubView>();
        }

        townHubView.Initialise(
            persistent.CampaignRegistry,
            persistent.TreatmentSystem,
            persistent.BankSystem,
            persistent.ShopSystem,
            persistent.RosterLoadoutSystem,
            persistent.CampaignContent != null ? persistent.CampaignContent.Contracts : null,
            persistent.ContractRewardSystem,
            persistent.ApplicationFlowController,
            persistent.PresentationAudio,
            persistent.JobMarketSystem,
            persistent.ContractPrepSystem,
            persistent.ExperienceSystem);
    }
}
