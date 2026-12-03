using System.Collections.Generic;
using Colony.Building;
using Colony.Data;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// Shows the obstacles and deposits of the map layout as placeholder boxes: obstacles as
    /// low grey blocks, deposits as flat tiles. They never change during a game, so the
    /// boxes are made once.
    /// </summary>
    public sealed class GroundFeaturesView : MonoBehaviour
    {
        private const float OBSTACLE_HEIGHT_METRES = 4f;

        // Thick enough to show above the ground, thin enough to read as part of it.
        private const float DEPOSIT_THICKNESS_METRES = 0.2f;
        private const string OBSTACLE_OBJECT_NAME = "Obstacle";

        [SerializeField] private Color _obstacleColor = new Color(0.3f, 0.3f, 0.32f);
        [SerializeField] private Color _depositColor = new Color(0.55f, 0.35f, 0.2f);

        public void Initialize(MapLayout layout, BuildSite site)
        {
            IReadOnlyList<RectInt> obstacleAreaList = layout.ObstacleAreas;
            for (int i = 0; i < obstacleAreaList.Count; i++)
            {
                ShowBox(
                    OBSTACLE_OBJECT_NAME,
                    GridArea.FromRect(obstacleAreaList[i]),
                    OBSTACLE_HEIGHT_METRES,
                    _obstacleColor,
                    site);
            }

            IReadOnlyList<DepositPlacement> depositPlacementList = layout.DepositPlacements;
            for (int i = 0; i < depositPlacementList.Count; i++)
            {
                DepositPlacement placement = depositPlacementList[i];
                ShowBox(
                    placement.Deposit.DisplayName,
                    GridArea.FromRect(placement.Cells),
                    DEPOSIT_THICKNESS_METRES,
                    _depositColor,
                    site);
            }
        }

        private void ShowBox(string objectName, GridArea area, float heightMetres, Color color, BuildSite site)
        {
            BuildingPlaceholder box = BuildingPlaceholder.Create(objectName, transform);
            box.StandOn(site.GetWorldCenter(area), site.GetSizeMetres(area), heightMetres);
            box.SetColor(color);
        }
    }
}
