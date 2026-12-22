using System;
using System.Collections.Generic;
using Colony.Building;
using Colony.Data;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// Shows the deposits of the map layout as placeholder blocks. Obstacles get no marker:
    /// they are the rocks, craters and high ground the player already sees on the terrain.
    /// Deposits never change during a game, so the blocks are made once.
    /// </summary>
    public sealed class GroundFeaturesView : MonoBehaviour
    {
        // The block's flat top lies at the build level, where a drill's floor will stand. The
        // game does not know the terrain height, so the block reaches down further than the
        // deepest ground under the build level and the terrain hides the rest of it.
        private const float DEPOSIT_BLOCK_DEPTH_METRES = 10f;

        [SerializeField] private Material _boxMaterial;
        [SerializeField] private Color _depositColor = new Color(0.55f, 0.35f, 0.2f);

        public void Initialize(MapLayout layout, BuildSite site)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            if (site == null)
            {
                throw new ArgumentNullException(nameof(site));
            }

            IReadOnlyList<DepositPlacement> depositPlacementList = layout.DepositPlacements;
            for (int i = 0; i < depositPlacementList.Count; i++)
            {
                DepositPlacement placement = depositPlacementList[i];
                ShowDepositBlock(placement.Deposit.DisplayName, GridArea.FromRect(placement.Cells), site);
            }
        }

        private void ShowDepositBlock(string objectName, GridArea area, BuildSite site)
        {
            Vector3 blockFloorCenter = site.GetWorldCenter(area) + (Vector3.down * DEPOSIT_BLOCK_DEPTH_METRES);
            PlaceholderBox block = PlaceholderBox.Create(objectName, transform, _boxMaterial);
            block.StandOn(blockFloorCenter, site.GetSizeMetres(area), DEPOSIT_BLOCK_DEPTH_METRES);
            block.SetColor(_depositColor);
        }
    }
}
