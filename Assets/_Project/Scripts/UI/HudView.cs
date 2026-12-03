using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Colony.UI
{
    /// <summary>
    /// The panel in the top left corner: the day, the time of day, and every resource with how
    /// much is stored out of how much fits. It only reads the game's state; nothing on it can
    /// be clicked yet.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        // Names and classes defined in Hud.uxml and Hud.uss.
        private const string DAY_LABEL_NAME = "day-label";
        private const string TIME_LABEL_NAME = "time-label";
        private const string RESOURCE_LIST_NAME = "resource-list";
        private const string RESOURCE_ROW_CLASS = "resource-row";
        private const string RESOURCE_NAME_CLASS = "resource-name";
        private const string RESOURCE_AMOUNT_CLASS = "resource-amount";

        private const int NOTHING_SHOWN_YET = -1;

        [SerializeField] private UIDocument _document;

        private readonly Dictionary<ResourceDefinition, Label> _amountLabelByResource =
            new Dictionary<ResourceDefinition, Label>();

        private GameCalendar _calendar;
        private GlobalStorage _storage;
        private IReadOnlyList<ResourceDefinition> _resourceList;
        private EventBus _eventBus;
        private Action<StoredAmountChanged> _storedAmountChangedHandler;
        private Action<StorageCapacityChanged> _storageCapacityChangedHandler;

        private Label _dayLabel;
        private Label _timeLabel;
        private int _shownDayIndex = NOTHING_SHOWN_YET;
        private int _shownMinuteOfDay = NOTHING_SHOWN_YET;

        /// <summary>
        /// Remembers what to show. The labels are found in <see cref="Start"/>, once the
        /// UI Document has built its layout.
        /// </summary>
        /// <param name="resources">Resources to list, in this order; normally the game database's list.</param>
        public void Initialize(
            GameCalendar calendar,
            GlobalStorage storage,
            IReadOnlyList<ResourceDefinition> resources,
            EventBus eventBus)
        {
            _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _resourceList = resources ?? throw new ArgumentNullException(nameof(resources));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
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
                    $"'{DAY_LABEL_NAME}', '{TIME_LABEL_NAME}' and '{RESOURCE_LIST_NAME}'.",
                    this);
                return;
            }

            for (int i = 0; i < _resourceList.Count; i++)
            {
                AddResourceRow(resourceListElement, _resourceList[i]);
            }

            // Kept in a field so Unsubscribe receives the same delegate that was subscribed.
            _storedAmountChangedHandler = ShowStoredAmount;
            _eventBus.Subscribe(_storedAmountChangedHandler);
            _storageCapacityChangedHandler = ShowCapacity;
            _eventBus.Subscribe(_storageCapacityChangedHandler);
        }

        private void Update()
        {
            if (_dayLabel == null)
            {
                return;
            }

            // Read every frame, but the text is rebuilt only when it would change, so most
            // frames allocate nothing.
            int dayIndex = _calendar.DayIndex;
            if (dayIndex != _shownDayIndex)
            {
                _shownDayIndex = dayIndex;
                _dayLabel.text = HudText.FormatDay(dayIndex);
            }

            int minuteOfDay = HudText.GetMinuteOfDay(_calendar.DayProgress);
            if (minuteOfDay != _shownMinuteOfDay)
            {
                _shownMinuteOfDay = minuteOfDay;
                _timeLabel.text = HudText.FormatTimeOfDay(minuteOfDay);
            }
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
        }

        private bool TryFindLabels(out VisualElement resourceListElement)
        {
            resourceListElement = null;
            if (_document == null)
            {
                return false;
            }

            VisualElement root = _document.rootVisualElement;
            _dayLabel = root.Q<Label>(DAY_LABEL_NAME);
            _timeLabel = root.Q<Label>(TIME_LABEL_NAME);
            resourceListElement = root.Q<VisualElement>(RESOURCE_LIST_NAME);
            return _dayLabel != null && _timeLabel != null && resourceListElement != null;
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

        private void ShowCapacity(StorageCapacityChanged change)
        {
            if (_amountLabelByResource.TryGetValue(change.Resource, out Label amountLabel))
            {
                amountLabel.text = HudText.FormatStoredAmount(_storage.GetAmount(change.Resource), change.Capacity);
            }
        }
    }
}
