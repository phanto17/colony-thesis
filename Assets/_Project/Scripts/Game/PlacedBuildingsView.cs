using System;
using System.Collections.Generic;
using Colony.Building;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// Shows every building that stands on the grid as a box in the scene, and takes the box
    /// away when the building is removed.
    /// </summary>
    public sealed class PlacedBuildingsView : MonoBehaviour
    {
        [SerializeField] private Material _boxMaterial;
        [SerializeField] private Color _buildingColor = Color.gray;

        private readonly Dictionary<PlacedBuilding, PlaceholderBox> _boxByBuilding =
            new Dictionary<PlacedBuilding, PlaceholderBox>();

        private BuildingRegistry _registry;
        private BuildSite _site;

        public void Initialize(BuildingRegistry registry, BuildSite site)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _site = site ?? throw new ArgumentNullException(nameof(site));
            _registry.OnBuildingPlaced += ShowBuilding;
            _registry.OnBuildingRemoved += HideBuilding;
        }

        private void OnDestroy()
        {
            if (_registry != null)
            {
                _registry.OnBuildingPlaced -= ShowBuilding;
                _registry.OnBuildingRemoved -= HideBuilding;
            }
        }

        private void ShowBuilding(PlacedBuilding placedBuilding)
        {
            PlaceholderBox box = PlaceholderBox.Create(
                placedBuilding.Definition.DisplayName,
                transform,
                _boxMaterial);
            box.StandOn(
                _site.GetWorldCenter(placedBuilding.Area),
                _site.GetSizeMetres(placedBuilding.Area));
            box.SetColor(_buildingColor);
            _boxByBuilding.Add(placedBuilding, box);
        }

        private void HideBuilding(PlacedBuilding removedBuilding)
        {
            // Every building is shown when it is placed, so a missing box is a bug; the indexer
            // throws instead of hiding it.
            PlaceholderBox box = _boxByBuilding[removedBuilding];
            _boxByBuilding.Remove(removedBuilding);
            Destroy(box.gameObject);
        }
    }
}
