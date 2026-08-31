using System.Collections.Generic;
using UnityEngine;

public class PreviewVisualiser : MonoBehaviour
{
    private GridCoordinateSystem gridCoordinateSystem;
    private GridTileOverlay overlay;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        overlay ??= new GridTileOverlay(transform, gridCoordinateSystem, 0.09f, false);
    }

    public void Show(IPreviewData previewData)
    {
        Clear();

        switch (previewData)
        {
            case PathPreviewData pathPreviewData:
                DrawTiles(pathPreviewData.Path, new Color(0.45f, 0.7f, 1f, 0.5f));
                break;

            case AttackTargetPreviewData attackTargetPreviewData:
                DrawTiles(
                    new[] { attackTargetPreviewData.Target.GridPos },
                    new Color(0.86f, 0.12f, 0.1f, 0.7f));
                break;

            case AreaPreviewData areaPreviewData:
                Color areaColor = areaPreviewData.Color.a > 0f
                    ? areaPreviewData.Color
                    : new Color(1f, 0.45f, 0.12f, 0.5f);
                DrawTiles(areaPreviewData.Tiles, areaColor);
                break;

            case KnockbackPreviewData knockbackPreviewData:
                DrawTiles(
                    new[] { knockbackPreviewData.TargetPos, knockbackPreviewData.DestinationPos },
                    new Color(0.95f, 0.55f, 0.2f, 0.55f));
                break;

            case ChargePreviewData chargePreviewData:
                List<Vector3Int> chargeTiles = new List<Vector3Int>();
                if (chargePreviewData.Path != null)
                {
                    chargeTiles.AddRange(chargePreviewData.Path);
                }

                chargeTiles.Add(chargePreviewData.TargetPos);
                chargeTiles.Add(chargePreviewData.KnockbackDestination);
                DrawTiles(chargeTiles, new Color(0.95f, 0.55f, 0.2f, 0.55f));
                break;

            case SwapPreviewData swapPreviewData:
                DrawTiles(
                    new[] { swapPreviewData.UserPos, swapPreviewData.TargetPos },
                    new Color(0.55f, 0.85f, 1f, 0.55f));
                break;
        }
    }

    public void Clear()
    {
        overlay?.Clear();
    }

    private void DrawTiles(IReadOnlyList<Vector3Int> tiles, Color color)
    {
        if (overlay == null && gridCoordinateSystem != null)
        {
            overlay = new GridTileOverlay(transform, gridCoordinateSystem, 0.09f, false);
        }

        overlay?.Show(tiles, color);
    }
}
