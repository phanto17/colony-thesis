using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Population;
using UnityEngine;
using UnityEngine.UIElements;

namespace Colony.UI
{
    /// <summary>
    /// The row of buttons on the HUD panel that pauses the game and chooses its speed: one
    /// pause button and one button per speed in the simulation settings. It shows which
    /// speed is chosen and whether time is stopped, and greys the buttons out once the
    /// colony is lost. The rules themselves are in <see cref="GameSpeedControl"/>.
    /// </summary>
    public sealed class TimeControlsView : MonoBehaviour
    {
        // Names and classes defined in Hud.uxml and Hud.uss.
        private const string ROW_ELEMENT_NAME = "time-controls";
        private const string BUTTON_CLASS = "time-button";
        private const string CHOSEN_BUTTON_CLASS = "time-button--chosen";
        private const string PAUSED_BUTTON_CLASS = "time-button--paused";

        [SerializeField] private UIDocument _document;

        private readonly List<Button> _speedButtonList = new List<Button>();

        private GameSpeedControl _control;
        private VisualElement _row;
        private Button _pauseButton;

        // What the buttons show now, so they are restyled only when it changes.
        private bool _isShownPaused;
        private bool _isShownLocked;
        private int _shownSpeedIndex = GameSpeedControl.NO_SPEED_CHOSEN;

        /// <summary>
        /// Remembers what to control. The buttons are built in <see cref="Start"/>, once the
        /// UI Document has built its layout.
        /// </summary>
        /// <param name="speeds">The speeds to offer, slowest first; normally from the simulation settings.</param>
        public void Initialize(SimulationClock clock, IReadOnlyList<double> speeds, PopulationSystem population)
        {
            _control = new GameSpeedControl(clock, speeds, population);
        }

        /// <summary>Stops or starts time, as the pause button does. Used by the Space key.</summary>
        public void TogglePause()
        {
            _control?.TogglePause();
        }

        private void Start()
        {
            if (_control == null)
            {
                Debug.LogError($"{nameof(TimeControlsView)} was not initialised.", this);
                return;
            }

            _row = _document != null ? _document.rootVisualElement.Q<VisualElement>(ROW_ELEMENT_NAME) : null;
            if (_row == null)
            {
                Debug.LogError(
                    $"{nameof(TimeControlsView)}: assign a UI Document whose layout has an element named " +
                    $"'{ROW_ELEMENT_NAME}'. The game can still be paused with Space.",
                    this);
                return;
            }

            _pauseButton = AddButton(HudText.PAUSE_BUTTON_TEXT, _control.TogglePause);
            IReadOnlyList<double> speedList = _control.Speeds;
            for (int i = 0; i < speedList.Count; i++)
            {
                // A copy for the click handler; the handlers are made once, here.
                int speedIndex = i;
                _speedButtonList.Add(AddButton(HudText.FormatSpeed(speedList[i]), () => _control.ChooseSpeed(speedIndex)));
            }

            ShowState(_control.IsPaused, _control.IsLocked, _control.ChosenSpeedIndex);
        }

        private void Update()
        {
            if (_pauseButton == null)
            {
                return;
            }

            // Read every frame, because time also stops or starts without a button: when the
            // colony is lost and after a quick load. The buttons change only when the state does.
            bool isPaused = _control.IsPaused;
            bool isLocked = _control.IsLocked;
            int speedIndex = _control.ChosenSpeedIndex;
            if (isPaused != _isShownPaused || isLocked != _isShownLocked || speedIndex != _shownSpeedIndex)
            {
                ShowState(isPaused, isLocked, speedIndex);
            }
        }

        private Button AddButton(string text, Action onClicked)
        {
            // Not focusable: a focused button would also be clicked by Space, which already
            // toggles the pause, so one press would act twice.
            Button button = new Button(onClicked) { text = text, focusable = false };
            button.AddToClassList(BUTTON_CLASS);
            _row.Add(button);
            return button;
        }

        private void ShowState(bool isPaused, bool isLocked, int speedIndex)
        {
            _isShownPaused = isPaused;
            _isShownLocked = isLocked;
            _shownSpeedIndex = speedIndex;

            // Disabled buttons are greyed out by the theme and ignore clicks.
            _row.SetEnabled(!isLocked);
            _pauseButton.EnableInClassList(PAUSED_BUTTON_CLASS, isPaused);
            for (int i = 0; i < _speedButtonList.Count; i++)
            {
                // The speed stays marked while paused, so the player sees what a resume returns to.
                _speedButtonList[i].EnableInClassList(CHOSEN_BUTTON_CLASS, i == speedIndex);
            }
        }
    }
}
