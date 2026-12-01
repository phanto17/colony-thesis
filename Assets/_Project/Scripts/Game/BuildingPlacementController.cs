using System.Collections.Generic;
using Colony.Building;
using Colony.Data;
using Colony.UI;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// Lets the player pick a building with a number key or a button of the picker bar, shows
    /// a preview that snaps to the grid under the pointer, places the building on a click when
    /// the spot is allowed and storage can pay, and removes the building under the pointer on
    /// a right click. Clicks on the picker bar never reach the world behind it.
    /// </summary>
    public sealed class BuildingPlacementController : MonoBehaviour
    {
        private const string PREVIEW_OBJECT_NAME = "Building Preview";

        [SerializeField] private Color _allowedColor = Color.green;
        [SerializeField] private Color _refusedColor = Color.red;

        private PrototypeControls _controls;
        private BuildSite _site;
        private BuildingRegistry _registry;
        private BuildingPickerView _picker;
        private IReadOnlyList<BuildingDefinition> _placeableBuildingList;
        private BuildingDefinition _selectedBuilding;
        private BuildingPlaceholder _preview;

        public void Initialize(
            PrototypeControls controls,
            BuildSite site,
            BuildingRegistry registry,
            BuildingPickerView picker,
            IReadOnlyList<BuildingDefinition> placeableBuildingList)
        {
            _controls = controls;
            _site = site;
            _registry = registry;
            _picker = picker;
            _placeableBuildingList = placeableBuildingList;
            _preview = BuildingPlaceholder.Create(PREVIEW_OBJECT_NAME, transform);
            _preview.Hide();
            _picker.OnBuildingPicked += Select;
            Select(placeableBuildingList[0]);
        }

        private void Start()
        {
            if (_controls == null)
            {
                Debug.LogError(
                    $"{nameof(BuildingPlacementController)} was not initialised by {nameof(GameBootstrap)}.",
                    this);
                enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (_picker != null)
            {
                _picker.OnBuildingPicked -= Select;
            }
        }

        private void Update()
        {
            SelectBuildingPickedByKey();

            Vector2 pointerPosition = _controls.PointerPosition;
            if (_picker.IsPointerOverBar(pointerPosition))
            {
                _preview.Hide();
                return;
            }

            if (_controls.WasRemovePressedThisFrame)
            {
                RemoveBuildingUnderPointer(pointerPosition);
            }

            if (!_site.TryGetAreaUnderPointer(pointerPosition, _selectedBuilding, out GridArea area))
            {
                _preview.Hide();
                return;
            }

            PlacementResult result = _registry.CheckPlacement(_selectedBuilding, area.Origin);
            ShowPreview(area, result);

            if (_controls.WasPlacePressedThisFrame)
            {
                _registry.TryPlace(_selectedBuilding, area.Origin);
            }
        }

        private void Select(BuildingDefinition building)
        {
            _selectedBuilding = building;
            _picker.ShowSelected(building);
        }

        private void SelectBuildingPickedByKey()
        {
            int? pickedIndex = _controls.GetBuildingIndexPickedThisFrame();
            if (pickedIndex.HasValue && pickedIndex.Value < _placeableBuildingList.Count)
            {
                Select(_placeableBuildingList[pickedIndex.Value]);
            }
        }

        private void RemoveBuildingUnderPointer(Vector2 pointerPosition)
        {
            if (_site.TryGetCellUnderPointer(pointerPosition, out GridCell cell)
                && _registry.TryGetBuildingAt(cell, out PlacedBuilding building))
            {
                _registry.Remove(building);
            }
        }

        private void ShowPreview(GridArea area, PlacementResult result)
        {
            _preview.StandOn(_site.GetWorldCenter(area), _site.GetSizeMetres(area));
            _preview.SetColor(result == PlacementResult.Allowed ? _allowedColor : _refusedColor);
            _preview.Show();
        }
    }
}
