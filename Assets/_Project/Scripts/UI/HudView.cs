using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using Colony.Population;
using UnityEngine;
using UnityEngine.UIElements;

namespace Colony.UI
{
    /// <summary>
    /// The panel in the top left corner: the day, the time of day, every resource with how
    /// much is stored out of how much fits, the energy produced and used each second, a warning
    /// while the colony has no power, how many colonists are alive, a message once the colony
    /// is lost, and a short message after a quick save or load. It only reads the game's state;
    /// the pause and speed buttons on the same panel belong to <see cref="TimeControlsView"/>.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        // Names and classes defined in Hud.uxml and Hud.uss.
        private const string PANEL_ELEMENT_NAME = "hud-panel";
        private const string DAY_LABEL_NAME = "day-label";
        private const string TIME_LABEL_NAME = "time-label";
        private const string RESOURCE_LIST_NAME = "resource-list";
        private const string RESOURCE_ROW_CLASS = "resource-row";
        private const string RESOURCE_NAME_CLASS = "resource-name";
        private const string RESOURCE_AMOUNT_CLASS = "resource-amount";
        private const string POWER_LABEL_NAME = "power-label";
        private const string NO_POWER_LABEL_NAME = "no-power-label";
        private const string COLONISTS_LABEL_NAME = "colonists-label";
        private const string COLONY_LOST_LABEL_NAME = "colony-lost-label";
        private const string MESSAGE_LABEL_NAME = "message-label";

        private const float MESSAGE_SHOWN_SECONDS = 4f;

        [SerializeField] private UIDocument _document;

        private readonly Dictionary<ResourceDefinition, Label> _amountLabelByResource =
            new Dictionary<ResourceDefinition, Label>();

        private GameCalendar _calendar;
        private GlobalStorage _storage;
        private IReadOnlyList<ResourceDefinition> _resourceList;
        private PowerSystem _power;
        private PopulationSystem _population;
        private EventBus _eventBus;
        private Action<StoredAmountChanged> _storedAmountChangedHandler;
        private Action<StorageCapacityChanged> _storageCapacityChangedHandler;
        private Action<PowerStateChanged> _powerStateChangedHandler;
        private Action<ColonistCountChanged> _colonistCountChangedHandler;
        private Action<ColonyLost> _colonyLostHandler;

        private VisualElement _panel;
        private Label _dayLabel;
        private Label _timeLabel;
        private Label _powerLabel;
        private Label _noPowerLabel;
        private Label _colonistsLabel;
        private Label _colonyLostLabel;
        private Label _messageLabel;
        private bool _isLayoutFound;
        private float? _messageHideTime;

        // What the labels show now, so their text is rebuilt only when it would change. Null
        // until the first text is shown.
        private int? _shownDayIndex;
        private int? _shownMinuteOfDay;
        private float? _shownProductionPerSecond;
        private int? _shownUsePerSecond;

        /// <summary>
        /// Remembers what to show. The labels are found in <see cref="Start"/>, once the
        /// UI Document has built its layout.
        /// </summary>
        /// <param name="resourceList">Resources to list, in this order; normally the game database's list.</param>
        public void Initialize(
            GameCalendar calendar,
            GlobalStorage storage,
            IReadOnlyList<ResourceDefinition> resourceList,
            PowerSystem power,
            PopulationSystem population,
            EventBus eventBus)
        {
            _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _resourceList = resourceList ?? throw new ArgumentNullException(nameof(resourceList));
            _power = power ?? throw new ArgumentNullException(nameof(power));
            _population = population ?? throw new ArgumentNullException(nameof(population));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        /// <summary>
        /// Shows a short message, such as "Game saved", under the colonists for a few seconds.
        /// A new message replaces the one shown.
        /// </summary>
        public void ShowMessage(string message)
        {
            if (message == null)
            {
                throw new ArgumentNullException(nameof(message));
            }

            if (!_isLayoutFound)
            {
                return;
            }

            _messageLabel.text = message;
            _messageLabel.style.display = DisplayStyle.Flex;
            // Unscaled, like the simulation clock: the message must also go away while the game is paused.
            _messageHideTime = Time.unscaledTime + MESSAGE_SHOWN_SECONDS;
        }

        /// <summary>
        /// Answers whether the pointer is over the panel, so a click on it, for example on a
        /// speed button, does not also place or remove a building behind it. Allocates nothing;
        /// asked every frame.
        /// </summary>
        /// <param name="screenPosition">Pointer position in pixels, origin at the bottom left.</param>
        public bool IsPointerOverPanel(Vector2 screenPosition)
        {
            return PanelPointer.IsOver(_panel, screenPosition);
        }

        private void Start()
        {
            if (_calendar == null)
            {
                Debug.LogError($"{nameof(HudView)} was not initialised.", this);
                return;
            }

            if (!TryFindLabels(out VisualElement resourceListElement))
            {
                Debug.LogError(
                    $"{nameof(HudView)}: assign a UI Document whose layout has the elements " +
                    $"'{PANEL_ELEMENT_NAME}', '{DAY_LABEL_NAME}', '{TIME_LABEL_NAME}', '{RESOURCE_LIST_NAME}', " +
                    $"'{POWER_LABEL_NAME}', '{NO_POWER_LABEL_NAME}', '{COLONISTS_LABEL_NAME}', " +
                    $"'{COLONY_LOST_LABEL_NAME}' and '{MESSAGE_LABEL_NAME}'. The HUD stays empty until then.",
                    this);
                return;
            }

            _isLayoutFound = true;

            for (int i = 0; i < _resourceList.Count; i++)
            {
                AddResourceRow(resourceListElement, _resourceList[i]);
            }

            // Kept in a field so Unsubscribe receives the same delegate that was subscribed.
            _storedAmountChangedHandler = ShowStoredAmount;
            _eventBus.Subscribe(_storedAmountChangedHandler);
            _storageCapacityChangedHandler = ShowCapacity;
            _eventBus.Subscribe(_storageCapacityChangedHandler);
            _powerStateChangedHandler = ShowPowerState;
            _eventBus.Subscribe(_powerStateChangedHandler);
            ShowPowerState(new PowerStateChanged(_power.IsPowered));
            _colonistCountChangedHandler = ShowColonistCount;
            _eventBus.Subscribe(_colonistCountChangedHandler);
            _colonyLostHandler = ShowColonyLost;
            _eventBus.Subscribe(_colonyLostHandler);
            ShowColonistCount(new ColonistCountChanged(_population.ColonistCount));
        }

        private void Update()
        {
            // False when Start stopped early; a HUD with a label missing shows nothing at all
            // instead of failing on that label every frame.
            if (!_isLayoutFound)
            {
                return;
            }

            // Read every frame, but each text is rebuilt only when it would change, so most
            // frames allocate nothing.
            RefreshDay();
            RefreshTimeOfDay();
            RefreshPowerBalance();
            HideMessageWhenTimeIsUp();
        }

        private void OnDestroy()
        {
            if (_storedAmountChangedHandler != null)
            {
                _eventBus.Unsubscribe(_storedAmountChangedHandler);
            }

            if (_storageCapacityChangedHandler != null)
            {
                _eventBus.Unsubscribe(_storageCapacityChangedHandler);
            }

            if (_powerStateChangedHandler != null)
            {
                _eventBus.Unsubscribe(_powerStateChangedHandler);
            }

            if (_colonistCountChangedHandler != null)
            {
                _eventBus.Unsubscribe(_colonistCountChangedHandler);
            }

            if (_colonyLostHandler != null)
            {
                _eventBus.Unsubscribe(_colonyLostHandler);
            }
        }

        private void RefreshDay()
        {
            int dayIndex = _calendar.DayIndex;
            if (dayIndex != _shownDayIndex)
            {
                _shownDayIndex = dayIndex;
                _dayLabel.text = HudText.FormatDay(dayIndex);
            }
        }

        private void RefreshTimeOfDay()
        {
            int minuteOfDay = HudText.GetMinuteOfDay(_calendar.DayProgress);
            if (minuteOfDay != _shownMinuteOfDay)
            {
                _shownMinuteOfDay = minuteOfDay;
                _timeLabel.text = HudText.FormatTimeOfDay(minuteOfDay);
            }
        }

        // Production changes at sunrise and sunset, which have no event of their own.
        private void RefreshPowerBalance()
        {
            float productionPerSecond = _power.ProductionPerSecond;
            int usePerSecond = _power.UsePerSecond;
            if (productionPerSecond != _shownProductionPerSecond || usePerSecond != _shownUsePerSecond)
            {
                _shownProductionPerSecond = productionPerSecond;
                _shownUsePerSecond = usePerSecond;
                _powerLabel.text = HudText.FormatPowerBalance(productionPerSecond, usePerSecond);
            }
        }

        private bool TryFindLabels(out VisualElement resourceListElement)
        {
            resourceListElement = null;
            if (_document == null)
            {
                return false;
            }

            VisualElement root = _document.rootVisualElement;
            _panel = root.Q<VisualElement>(PANEL_ELEMENT_NAME);
            _dayLabel = root.Q<Label>(DAY_LABEL_NAME);
            _timeLabel = root.Q<Label>(TIME_LABEL_NAME);
            resourceListElement = root.Q<VisualElement>(RESOURCE_LIST_NAME);
            _powerLabel = root.Q<Label>(POWER_LABEL_NAME);
            _noPowerLabel = root.Q<Label>(NO_POWER_LABEL_NAME);
            _colonistsLabel = root.Q<Label>(COLONISTS_LABEL_NAME);
            _colonyLostLabel = root.Q<Label>(COLONY_LOST_LABEL_NAME);
            _messageLabel = root.Q<Label>(MESSAGE_LABEL_NAME);
            return _panel != null
                && _dayLabel != null
                && _timeLabel != null
                && resourceListElement != null
                && _powerLabel != null
                && _noPowerLabel != null
                && _colonistsLabel != null
                && _colonyLostLabel != null
                && _messageLabel != null;
        }

        private void AddResourceRow(VisualElement resourceListElement, ResourceDefinition resource)
        {
            VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList(RESOURCE_ROW_CLASS);

            Label nameLabel = new Label(resource.DisplayName) { pickingMode = PickingMode.Ignore };
            nameLabel.AddToClassList(RESOURCE_NAME_CLASS);
            row.Add(nameLabel);

            Label amountLabel = new Label(
                HudText.FormatStoredAmount(_storage.GetAmount(resource), _storage.GetCapacity(resource)))
            {
                pickingMode = PickingMode.Ignore,
            };
            amountLabel.AddToClassList(RESOURCE_AMOUNT_CLASS);
            row.Add(amountLabel);

            resourceListElement.Add(row);
            _amountLabelByResource.Add(resource, amountLabel);
        }

        private void ShowStoredAmount(StoredAmountChanged change)
        {
            if (_amountLabelByResource.TryGetValue(change.Resource, out Label amountLabel))
            {
                amountLabel.text = HudText.FormatStoredAmount(change.Amount, _storage.GetCapacity(change.Resource));
            }
        }

        private void ShowPowerState(PowerStateChanged change)
        {
            _noPowerLabel.style.display = change.IsPowered ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // Loading a game announces the restored count but no ColonyLost, so the lost label is
        // read from the population here too: a loaded colony can be lost or alive again.
        private void ShowColonistCount(ColonistCountChanged change)
        {
            _colonistsLabel.text = HudText.FormatColonists(change.ColonistCount);
            ShowWhetherColonyIsLost();
        }

        private void ShowColonyLost(ColonyLost lost)
        {
            ShowWhetherColonyIsLost();
        }

        private void ShowWhetherColonyIsLost()
        {
            _colonyLostLabel.style.display = _population.IsLost ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void HideMessageWhenTimeIsUp()
        {
            if (_messageHideTime.HasValue && Time.unscaledTime >= _messageHideTime.Value)
            {
                _messageHideTime = null;
                _messageLabel.style.display = DisplayStyle.None;
            }
        }

        private void ShowCapacity(StorageCapacityChanged change)
        {
            if (_amountLabelByResource.TryGetValue(change.Resource, out Label amountLabel))
            {
                amountLabel.text = HudText.FormatStoredAmount(_storage.GetAmount(change.Resource), change.Capacity);
            }
        }
    }
}
