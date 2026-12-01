using System;
using System.Collections.Generic;
using System.Text;
using Colony.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Colony.UI
{
    /// <summary>
    /// The bar of buttons at the bottom of the screen, one per building the player can place.
    /// Each button shows the building's number key, name and build cost. The view only
    /// reports clicks and shows which building is chosen; the choice itself is kept by
    /// whoever listens to <see cref="OnBuildingPicked"/>.
    /// </summary>
    public sealed class BuildingPickerView : MonoBehaviour
    {
        // Names and classes defined in BuildingPicker.uxml and BuildingPicker.uss.
        private const string BAR_ELEMENT_NAME = "building-picker";
        private const string BUTTON_CLASS = "building-button";
        private const string SELECTED_BUTTON_CLASS = "building-button--selected";

        private const string COST_SEPARATOR = " · ";
        private const string FREE_COST_TEXT = "free";

        [SerializeField] private UIDocument _document;

        private readonly Dictionary<BuildingDefinition, Button> _buttonByBuilding =
            new Dictionary<BuildingDefinition, Button>();

        private IReadOnlyList<BuildingDefinition> _buildingList;
        private BuildingDefinition _selectedBuilding;
        private VisualElement _bar;

        /// <summary>Raised when the player clicks the button of a building.</summary>
        public event Action<BuildingDefinition> OnBuildingPicked;

        /// <summary>
        /// Remembers which buildings to offer, in list order, so the first button matches key 1.
        /// The buttons are built in <see cref="Start"/>, once the UI Document has built its layout.
        /// </summary>
        public void Initialize(IReadOnlyList<BuildingDefinition> buildings)
        {
            _buildingList = buildings;
        }

        /// <summary>Highlights the button of the chosen building and no other.</summary>
        public void ShowSelected(BuildingDefinition building)
        {
            _selectedBuilding = building;
            RefreshHighlight();
        }

        /// <summary>
        /// Answers whether the pointer is over the bar, so a click there does not also place
        /// or remove a building behind it. Allocates nothing; asked every frame.
        /// </summary>
        /// <param name="screenPosition">Pointer position in pixels, origin at the bottom left.</param>
        public bool IsPointerOverBar(Vector2 screenPosition)
        {
            if (_bar == null || _bar.panel == null)
            {
                return false;
            }

            // The panel counts pixels from the top of the screen, the Input System from the bottom.
            Vector2 topLeftScreenPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(_bar.panel, topLeftScreenPosition);
            return _bar.worldBound.Contains(panelPosition);
        }

        private static string DescribeCost(IReadOnlyList<ResourceAmount> buildCost)
        {
            if (buildCost.Count == 0)
            {
                return FREE_COST_TEXT;
            }

            StringBuilder costText = new StringBuilder();
            for (int i = 0; i < buildCost.Count; i++)
            {
                if (i > 0)
                {
                    costText.Append(COST_SEPARATOR);
                }

                costText.Append(buildCost[i].Amount).Append(' ').Append(buildCost[i].Resource.DisplayName);
            }

            return costText.ToString();
        }

        private void Start()
        {
            if (_buildingList == null)
            {
                Debug.LogError($"{nameof(BuildingPickerView)} was not initialised.", this);
                return;
            }

            if (_document != null)
            {
                _bar = _document.rootVisualElement.Q<VisualElement>(BAR_ELEMENT_NAME);
            }

            if (_bar == null)
            {
                Debug.LogError(
                    $"{nameof(BuildingPickerView)}: assign a UI Document whose layout has an element " +
                    $"named '{BAR_ELEMENT_NAME}'. Buildings can still be picked with the number keys.",
                    this);
                return;
            }

            for (int i = 0; i < _buildingList.Count; i++)
            {
                AddButton(_buildingList[i], i);
            }

            RefreshHighlight();
        }

        private void AddButton(BuildingDefinition building, int index)
        {
            int keyNumber = index + 1;
            Button button = new Button(() => OnBuildingPicked?.Invoke(building))
            {
                text = $"{keyNumber}. {building.DisplayName}\n{DescribeCost(building.BuildCost)}",
            };
            button.AddToClassList(BUTTON_CLASS);
            _bar.Add(button);
            _buttonByBuilding.Add(building, button);
        }

        private void RefreshHighlight()
        {
            foreach (KeyValuePair<BuildingDefinition, Button> entry in _buttonByBuilding)
            {
                entry.Value.EnableInClassList(SELECTED_BUTTON_CLASS, entry.Key == _selectedBuilding);
            }
        }
    }
}
