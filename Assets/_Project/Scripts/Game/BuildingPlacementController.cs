using System;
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
    /// a right click. A click on a factory opens its panel instead of placing. Clicks on the
    /// picker bar or the factory panel never reach the world behind them.
    /// </summary>
    public sealed class BuildingPlacementController : MonoBehaviour
    {
        private const string PREVIEW_OBJECT_NAME = "Building Preview";

        [SerializeField] private Material _boxMaterial;
        [SerializeField] private Color _allowedColor = Color.green;
        [SerializeField] private Color _refusedColor = Color.red;

        private PrototypeControls _controls;
        private BuildSite _site;
        private BuildingRegistry _registry;
        private BuildingPickerView _picker;
        private FactoryPanelView _factoryPanel;
        private HudView _hud;
        private IReadOnlyList<BuildingDefinition> _placeableBuildingList;
        private BuildingDefinition _selectedBuilding;
        private PlaceholderBox _preview;

        public void Initialize(
            PrototypeControls controls,
            BuildSite site,
            BuildingRegistry registry,
            BuildingPickerView picker,
            FactoryPanelView factoryPanel,
            HudView hud,
            IReadOnlyList<BuildingDefinition> placeableBuildingList)
        {
            if (placeableBuildingList == null)
            {
                throw new ArgumentNullException(nameof(placeableBuildingList));
            }

            if (placeableBuildingList.Count == 0)
            {
                throw new ArgumentException(
                    "There is no building to place; the list needs at least one.", nameof(placeableBuildingList));
            }

            // Unity objects are compared with == and not with ??: a destroyed one is not a
            // real null, but must be refused all the same.
            if (picker == null)
            {
                throw new ArgumentNullException(nameof(picker));
            }

            if (factoryPanel == null)
            {
                throw new ArgumentNullException(nameof(factoryPanel));
            }

            if (hud == null)
            {
                throw new ArgumentNullException(nameof(hud));
            }

            _controls = controls ?? throw new ArgumentNullException(nameof(controls));
            _site = site ?? throw new ArgumentNullException(nameof(site));
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _picker = picker;
            _factoryPanel = factoryPanel;
            _hud = hud;
            _placeableBuildingList = placeableBuildingList;
            _preview = PlaceholderBox.Create(PREVIEW_OBJECT_NAME, transform, _boxMaterial);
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
            if (IsPointerOverInterface(pointerPosition))
            {
                _preview.Hide();
                return;
            }

            if (_controls.WasRemovePressedThisFrame)
            {
                RemoveBuildingUnderPointer(pointerPosition);
            }

            if (_controls.WasPlacePressedThisFrame && TryOpenFactoryUnderPointer(pointerPosition))
            {
                _preview.Hide();
                return;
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

        private bool IsPointerOverInterface(Vector2 pointerPosition)
        {
            return _picker.IsPointerOverBar(pointerPosition)
                || _factoryPanel.IsPointerOverPanel(pointerPosition)
                || _hud.IsPointerOverPanel(pointerPosition);
        }

        private bool TryOpenFactoryUnderPointer(Vector2 pointerPosition)
        {
            if (!_site.TryGetCellUnderPointer(pointerPosition, out GridCell cell)
                || !_registry.TryGetBuildingAt(cell, out PlacedBuilding building)
                || building.ProductionQueue == null)
            {
                return false;
            }

            _factoryPanel.Open(building);
            return true;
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
