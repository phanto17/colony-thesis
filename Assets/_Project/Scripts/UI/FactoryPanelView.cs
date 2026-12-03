using System;
using System.Collections.Generic;
using System.Globalization;
using Colony.Building;
using Colony.Data;
using Colony.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Colony.UI
{
    /// <summary>
    /// The panel on the right that opens when the player clicks a factory. It lets the player
    /// pick a recipe, choose how many items, add the order, and cancel orders; it shows what
    /// each slot is making and warns when production is paused or short of materials. The rules
    /// themselves are in <see cref="ProductionQueue"/>; the panel only calls its public methods
    /// and reads its state.
    /// </summary>
    public sealed class FactoryPanelView : MonoBehaviour
    {
        /// <summary>The count stepper goes from 1 to this; a limit of the panel, not of the game.</summary>
        public const int MAX_ITEMS_PER_ORDER = 99;

        // Names and classes defined in FactoryPanel.uxml and FactoryPanel.uss.
        private const string PANEL_NAME = "factory-panel";
        private const string TITLE_LABEL_NAME = "factory-title";
        private const string CLOSE_BUTTON_NAME = "close-button";
        private const string RECIPE_LIST_NAME = "recipe-list";
        private const string FEWER_BUTTON_NAME = "fewer-button";
        private const string COUNT_LABEL_NAME = "count-label";
        private const string MORE_BUTTON_NAME = "more-button";
        private const string ADD_ORDER_BUTTON_NAME = "add-order-button";
        private const string WARNING_LABEL_NAME = "warning-label";
        private const string SLOT_LIST_NAME = "slot-list";
        private const string ORDER_LIST_NAME = "order-list";
        private const string RECIPE_BUTTON_CLASS = "factory-recipe-button";
        private const string SELECTED_RECIPE_BUTTON_CLASS = "factory-recipe-button--selected";
        private const string SLOT_TEXT_CLASS = "factory-slot-text";
        private const string ORDER_ROW_CLASS = "factory-order-row";
        private const string ORDER_TEXT_CLASS = "factory-order-text";
        private const string CANCEL_BUTTON_CLASS = "factory-cancel-button";
        private const string CANCEL_BUTTON_TEXT = "Cancel";

        private const int NOTHING_SHOWN_YET = -1;

        [SerializeField] private UIDocument _document;

        private readonly Dictionary<RecipeDefinition, Button> _recipeButtonByRecipe =
            new Dictionary<RecipeDefinition, Button>();

        // What the panel shows now, so the text is rebuilt only when it would change.
        private readonly List<Label> _slotLabelList = new List<Label>();
        private readonly List<ProductionSlotStatus> _shownSlotStatusList = new List<ProductionSlotStatus>();
        private readonly List<int> _shownSlotPercentList = new List<int>();
        private readonly List<ProductionOrder> _shownOrderList = new List<ProductionOrder>();
        private readonly List<int> _shownItemsLeftList = new List<int>();

        private BuildingRegistry _registry;
        private ProductionSystem _production;
        private IReadOnlyList<RecipeDefinition> _recipeList;
        private PlacedBuilding _shownBuilding;
        private RecipeDefinition _selectedRecipe;
        private int _itemsPerOrder = ProductionQueue.MIN_ORDER_ITEMS;
        private string _shownWarning;

        private VisualElement _panel;
        private Label _titleLabel;
        private VisualElement _recipeListElement;
        private Label _countLabel;
        private Button _fewerButton;
        private Button _moreButton;
        private Button _addOrderButton;
        private Button _closeButton;
        private Label _warningLabel;
        private VisualElement _slotListElement;
        private VisualElement _orderListElement;

        /// <summary>The factory whose panel is open, or null while the panel is closed.</summary>
        public PlacedBuilding ShownBuilding => _shownBuilding;

        /// <summary>
        /// Remembers what to offer and where to look. The layout is found in <see cref="Start"/>,
        /// once the UI Document has built it.
        /// </summary>
        /// <param name="recipes">Recipes every factory can make, in this order (the game database's list).</param>
        public void Initialize(
            BuildingRegistry registry,
            ProductionSystem production,
            IReadOnlyList<RecipeDefinition> recipes)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _production = production ?? throw new ArgumentNullException(nameof(production));
            _recipeList = recipes ?? throw new ArgumentNullException(nameof(recipes));
        }

        /// <summary>Opens the panel for a standing factory, or switches it to another one.</summary>
        public void Open(PlacedBuilding factory)
        {
            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            if (factory.ProductionQueue == null)
            {
                throw new ArgumentException($"'{factory.Definition.name}' has no production queue.", nameof(factory));
            }

            if (_panel == null)
            {
                return;
            }

            _shownBuilding = factory;
            _titleLabel.text = FactoryPanelText.FormatTitle(factory.Definition.DisplayName, factory.Level);
            CreateSlotLabels(factory.ProductionQueue.Slots.Count);
            RebuildOrderRows(factory.ProductionQueue);
            _shownWarning = null;
            _panel.style.display = DisplayStyle.Flex;
            Refresh();
        }

        public void Close()
        {
            _shownBuilding = null;
            if (_panel != null)
            {
                _panel.style.display = DisplayStyle.None;
            }
        }

        /// <summary>
        /// Answers whether the pointer is over the open panel, so a click there does not also
        /// place or remove a building behind it. Allocates nothing; asked every frame.
        /// </summary>
        /// <param name="screenPosition">Pointer position in pixels, origin at the bottom left.</param>
        public bool IsPointerOverPanel(Vector2 screenPosition)
        {
            if (_shownBuilding == null || _panel.panel == null)
            {
                return false;
            }

            // The panel counts pixels from the top of the screen, the Input System from the bottom.
            Vector2 topLeftScreenPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(_panel.panel, topLeftScreenPosition);
            return _panel.worldBound.Contains(panelPosition);
        }

        private static bool IsStillQueued(ProductionQueue queue, ProductionOrder order)
        {
            IReadOnlyList<ProductionOrder> orders = queue.Orders;
            for (int i = 0; i < orders.Count; i++)
            {
                if (orders[i] == order)
                {
                    return true;
                }
            }

            return false;
        }

        private void Start()
        {
            if (_registry == null)
            {
                Debug.LogError($"{nameof(FactoryPanelView)} was not initialised.", this);
                return;
            }

            if (!TryFindElements())
            {
                Debug.LogError(
                    $"{nameof(FactoryPanelView)}: assign a UI Document whose layout is FactoryPanel.uxml. " +
                    "Factories cannot be given orders until then.",
                    this);
                return;
            }

            for (int i = 0; i < _recipeList.Count; i++)
            {
                AddRecipeButton(_recipeList[i]);
            }

            _closeButton.clicked += Close;
            _fewerButton.clicked += ShowFewerItems;
            _moreButton.clicked += ShowMoreItems;
            _addOrderButton.clicked += AddOrder;
            _registry.OnBuildingRemoved += CloseIfShownBuildingRemoved;

            SelectRecipe(_recipeList.Count > 0 ? _recipeList[0] : null);
            ShowItemsPerOrder();
            Close();
        }

        private void OnDestroy()
        {
            if (_registry != null)
            {
                _registry.OnBuildingRemoved -= CloseIfShownBuildingRemoved;
            }
        }

        private void Update()
        {
            if (_shownBuilding != null)
            {
                Refresh();
            }
        }

        private bool TryFindElements()
        {
            if (_document == null)
            {
                return false;
            }

            VisualElement root = _document.rootVisualElement;
            _panel = root.Q<VisualElement>(PANEL_NAME);
            _titleLabel = root.Q<Label>(TITLE_LABEL_NAME);
            _closeButton = root.Q<Button>(CLOSE_BUTTON_NAME);
            _recipeListElement = root.Q<VisualElement>(RECIPE_LIST_NAME);
            _fewerButton = root.Q<Button>(FEWER_BUTTON_NAME);
            _countLabel = root.Q<Label>(COUNT_LABEL_NAME);
            _moreButton = root.Q<Button>(MORE_BUTTON_NAME);
            _addOrderButton = root.Q<Button>(ADD_ORDER_BUTTON_NAME);
            _warningLabel = root.Q<Label>(WARNING_LABEL_NAME);
            _slotListElement = root.Q<VisualElement>(SLOT_LIST_NAME);
            _orderListElement = root.Q<VisualElement>(ORDER_LIST_NAME);
            return _panel != null
                && _titleLabel != null
                && _closeButton != null
                && _recipeListElement != null
                && _fewerButton != null
                && _countLabel != null
                && _moreButton != null
                && _addOrderButton != null
                && _warningLabel != null
                && _slotListElement != null
                && _orderListElement != null;
        }

        private void AddRecipeButton(RecipeDefinition recipe)
        {
            Button button = new Button(() => SelectRecipe(recipe))
            {
                text = $"{recipe.DisplayName}: {FactoryPanelText.FormatRecipe(recipe)}",
            };
            button.AddToClassList(RECIPE_BUTTON_CLASS);
            _recipeListElement.Add(button);
            _recipeButtonByRecipe.Add(recipe, button);
        }

        private void SelectRecipe(RecipeDefinition recipe)
        {
            _selectedRecipe = recipe;
            foreach (KeyValuePair<RecipeDefinition, Button> entry in _recipeButtonByRecipe)
            {
                entry.Value.EnableInClassList(SELECTED_RECIPE_BUTTON_CLASS, entry.Key == recipe);
            }

            _addOrderButton.SetEnabled(recipe != null);
        }

        private void ShowFewerItems()
        {
            _itemsPerOrder = Math.Max(ProductionQueue.MIN_ORDER_ITEMS, _itemsPerOrder - 1);
            ShowItemsPerOrder();
        }

        private void ShowMoreItems()
        {
            _itemsPerOrder = Math.Min(MAX_ITEMS_PER_ORDER, _itemsPerOrder + 1);
            ShowItemsPerOrder();
        }

        private void ShowItemsPerOrder()
        {
            _countLabel.text = _itemsPerOrder.ToString(CultureInfo.InvariantCulture);
        }

        private void AddOrder()
        {
            if (_shownBuilding != null && _selectedRecipe != null)
            {
                _shownBuilding.ProductionQueue.AddOrder(_selectedRecipe, _itemsPerOrder);
            }
        }

        private void CloseIfShownBuildingRemoved(PlacedBuilding removedBuilding)
        {
            if (removedBuilding == _shownBuilding)
            {
                Close();
            }
        }

        private void CreateSlotLabels(int slotCount)
        {
            _slotListElement.Clear();
            _slotLabelList.Clear();
            _shownSlotStatusList.Clear();
            _shownSlotPercentList.Clear();
            for (int i = 0; i < slotCount; i++)
            {
                Label slotLabel = new Label();
                slotLabel.AddToClassList(SLOT_TEXT_CLASS);
                _slotListElement.Add(slotLabel);
                _slotLabelList.Add(slotLabel);
                _shownSlotStatusList.Add(ProductionSlotStatus.Idle);
                _shownSlotPercentList.Add(NOTHING_SHOWN_YET);
            }
        }

        // Read every frame, but text is rebuilt only when it would change, so most frames
        // allocate nothing.
        private void Refresh()
        {
            ProductionQueue queue = _shownBuilding.ProductionQueue;
            RefreshSlots(queue);
            if (HaveOrdersChanged(queue))
            {
                RebuildOrderRows(queue);
            }

            RefreshWarning(queue);
        }

        private void RefreshSlots(ProductionQueue queue)
        {
            for (int i = 0; i < _slotLabelList.Count; i++)
            {
                ProductionSlot slot = queue.Slots[i];
                ProductionSlotStatus status = slot.Status;
                int percentDone = FactoryPanelText.GetPercentDone(slot.TicksDone, slot.TicksNeeded);
                if (status == _shownSlotStatusList[i] && percentDone == _shownSlotPercentList[i])
                {
                    continue;
                }

                _shownSlotStatusList[i] = status;
                _shownSlotPercentList[i] = percentDone;
                string recipeName = slot.Recipe != null ? slot.Recipe.DisplayName : string.Empty;
                _slotLabelList[i].text = FactoryPanelText.FormatSlot(status, recipeName, percentDone);
            }
        }

        private bool HaveOrdersChanged(ProductionQueue queue)
        {
            IReadOnlyList<ProductionOrder> orders = queue.Orders;
            if (orders.Count != _shownOrderList.Count)
            {
                return true;
            }

            for (int i = 0; i < orders.Count; i++)
            {
                if (orders[i] != _shownOrderList[i] || orders[i].ItemsLeftToStart != _shownItemsLeftList[i])
                {
                    return true;
                }
            }

            return false;
        }

        private void RebuildOrderRows(ProductionQueue queue)
        {
            _orderListElement.Clear();
            _shownOrderList.Clear();
            _shownItemsLeftList.Clear();
            IReadOnlyList<ProductionOrder> orders = queue.Orders;
            if (orders.Count == 0)
            {
                Label emptyLabel = new Label(FactoryPanelText.NO_ORDERS_TEXT);
                emptyLabel.AddToClassList(ORDER_TEXT_CLASS);
                _orderListElement.Add(emptyLabel);
                return;
            }

            for (int i = 0; i < orders.Count; i++)
            {
                AddOrderRow(queue, orders[i]);
                _shownOrderList.Add(orders[i]);
                _shownItemsLeftList.Add(orders[i].ItemsLeftToStart);
            }
        }

        private void AddOrderRow(ProductionQueue queue, ProductionOrder order)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList(ORDER_ROW_CLASS);

            Label orderLabel = new Label(FactoryPanelText.FormatOrder(order.Recipe.DisplayName, order.ItemsLeftToStart));
            orderLabel.AddToClassList(ORDER_TEXT_CLASS);
            row.Add(orderLabel);

            // The order may have started its last item between this row being drawn and the
            // click, and then it is no longer in the queue.
            Button cancelButton = new Button(() =>
            {
                if (IsStillQueued(queue, order))
                {
                    queue.CancelOrder(order);
                }
            })
            {
                text = CANCEL_BUTTON_TEXT,
            };
            cancelButton.AddToClassList(CANCEL_BUTTON_CLASS);
            row.Add(cancelButton);

            _orderListElement.Add(row);
        }

        private void RefreshWarning(ProductionQueue queue)
        {
            string warning = FactoryPanelText.FormatWarning(_production.IsPaused, queue.IsWaitingForMaterials);
            if (warning == _shownWarning)
            {
                return;
            }

            _shownWarning = warning;
            _warningLabel.text = warning;
            _warningLabel.style.display = warning.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
