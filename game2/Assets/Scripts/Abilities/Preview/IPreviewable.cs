using UnityEngine;

public interface IPreviewable
{
    IPreviewData GetPreview(Unit user, AbilityTarget target);
}
