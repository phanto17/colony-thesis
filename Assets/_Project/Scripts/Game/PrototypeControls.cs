using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Colony.Game
{
    /// <summary>
    /// The player's controls in the prototype, read through the Input System:
    /// camera pan, zoom and turn, the pointer, placing and removing a building, picking which one,
    /// pausing the game, and quick save and quick load.
    /// </summary>
    public sealed class PrototypeControls : IDisposable
    {
        private const string POINTER_POSITION_BINDING = "<Pointer>/position";
        private const string PLACE_BINDING = "<Mouse>/leftButton";
        private const string REMOVE_BINDING = "<Mouse>/rightButton";
        private const string ZOOM_BINDING = "<Mouse>/scroll/y";
        private const string QUICK_SAVE_BINDING = "<Keyboard>/f5";
        private const string QUICK_LOAD_BINDING = "<Keyboard>/f9";
        private const string TURN_LEFT_BINDING = "<Keyboard>/q";
        private const string TURN_RIGHT_BINDING = "<Keyboard>/e";
        private const string PAUSE_BINDING = "<Keyboard>/space";
        private const string PAN_UP_KEY_BINDING = "<Keyboard>/w";
        private const string PAN_DOWN_KEY_BINDING = "<Keyboard>/s";
        private const string PAN_LEFT_KEY_BINDING = "<Keyboard>/a";
        private const string PAN_RIGHT_KEY_BINDING = "<Keyboard>/d";
        private const string PAN_UP_ARROW_BINDING = "<Keyboard>/upArrow";
        private const string PAN_DOWN_ARROW_BINDING = "<Keyboard>/downArrow";
        private const string PAN_LEFT_ARROW_BINDING = "<Keyboard>/leftArrow";
        private const string PAN_RIGHT_ARROW_BINDING = "<Keyboard>/rightArrow";
        private const string TWO_AXIS_COMPOSITE = "2DVector";
        private const string COMPOSITE_UP = "Up";
        private const string COMPOSITE_DOWN = "Down";
        private const string COMPOSITE_LEFT = "Left";
        private const string COMPOSITE_RIGHT = "Right";

        private static readonly string[] PICK_BUILDING_BINDINGS =
        {
            "<Keyboard>/1",
            "<Keyboard>/2",
            "<Keyboard>/3",
            "<Keyboard>/4",
            "<Keyboard>/5",
            "<Keyboard>/6",
            "<Keyboard>/7",
            "<Keyboard>/8",
            "<Keyboard>/9",
        };

        private readonly InputAction _pointerPositionAction;
        private readonly InputAction _placeAction;
        private readonly InputAction _removeAction;
        private readonly InputAction _zoomAction;
        private readonly InputAction _panAction;
        private readonly InputAction _quickSaveAction;
        private readonly InputAction _quickLoadAction;
        private readonly InputAction _turnLeftAction;
        private readonly InputAction _turnRightAction;
        private readonly InputAction _pauseAction;
        private readonly InputAction[] _pickBuildingActionArray;

        // Every action above, so switching them on and letting them go is one loop each and a
        // new action cannot be forgotten in one of the two.
        private readonly InputAction[] _allActionArray;

        public PrototypeControls()
        {
            _pointerPositionAction = new InputAction(
                nameof(PointerPosition),
                InputActionType.PassThrough,
                POINTER_POSITION_BINDING);
            _placeAction = new InputAction(
                nameof(WasPlacePressedThisFrame),
                InputActionType.Button,
                PLACE_BINDING);
            _removeAction = new InputAction(
                nameof(WasRemovePressedThisFrame),
                InputActionType.Button,
                REMOVE_BINDING);
            _zoomAction = new InputAction(
                nameof(ZoomDirection),
                InputActionType.PassThrough,
                ZOOM_BINDING);
            _panAction = CreatePanAction();
            _quickSaveAction = new InputAction(
                nameof(WasQuickSavePressedThisFrame),
                InputActionType.Button,
                QUICK_SAVE_BINDING);
            _quickLoadAction = new InputAction(
                nameof(WasQuickLoadPressedThisFrame),
                InputActionType.Button,
                QUICK_LOAD_BINDING);
            _turnLeftAction = new InputAction(
                nameof(TurnDirection),
                InputActionType.Button,
                TURN_LEFT_BINDING);
            _turnRightAction = new InputAction(
                nameof(TurnDirection),
                InputActionType.Button,
                TURN_RIGHT_BINDING);
            _pauseAction = new InputAction(
                nameof(WasPausePressedThisFrame),
                InputActionType.Button,
                PAUSE_BINDING);
            _pickBuildingActionArray = CreatePickBuildingActions();
            _allActionArray = CollectAllActions();
        }

        /// <summary>Pointer position on the screen in pixels, origin at the bottom left.</summary>
        public Vector2 PointerPosition => _pointerPositionAction.ReadValue<Vector2>();

        public bool WasPlacePressedThisFrame => _placeAction.WasPressedThisFrame();

        public bool WasRemovePressedThisFrame => _removeAction.WasPressedThisFrame();

        public bool WasQuickSavePressedThisFrame => _quickSaveAction.WasPressedThisFrame();

        public bool WasQuickLoadPressedThisFrame => _quickLoadAction.WasPressedThisFrame();

        /// <summary>True in the frame Space was pressed: stop time, or start it again.</summary>
        public bool WasPausePressedThisFrame => _pauseAction.WasPressedThisFrame();

        /// <summary>Requested camera movement: X is right, Y is forward, each from -1 to 1.</summary>
        public Vector2 Pan => _panAction.ReadValue<Vector2>();

        /// <summary>
        /// 1 when the wheel was rolled forward this frame, -1 when rolled back, 0 otherwise.
        /// Only the direction is used because the size of one wheel step differs between devices.
        /// </summary>
        public int ZoomDirection => Math.Sign(_zoomAction.ReadValue<float>());

        /// <summary>
        /// -1 while the key that moves the camera left (Q) is held, 1 while the key that
        /// moves it right (E) is held, 0 when neither or both are held.
        /// </summary>
        public int TurnDirection
        {
            get
            {
                int turnLeft = _turnLeftAction.IsPressed() ? 1 : 0;
                int turnRight = _turnRightAction.IsPressed() ? 1 : 0;
                return turnRight - turnLeft;
            }
        }

        /// <summary>
        /// Position in the list of buildings of the number key pressed this frame
        /// (key 1 is position 0), or null when none was pressed.
        /// </summary>
        public int? GetBuildingIndexPickedThisFrame()
        {
            for (int i = 0; i < _pickBuildingActionArray.Length; i++)
            {
                if (_pickBuildingActionArray[i].WasPressedThisFrame())
                {
                    return i;
                }
            }

            return null;
        }

        public void Enable()
        {
            for (int i = 0; i < _allActionArray.Length; i++)
            {
                _allActionArray[i].Enable();
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < _allActionArray.Length; i++)
            {
                _allActionArray[i].Dispose();
            }
        }

        private static InputAction CreatePanAction()
        {
            InputAction panAction = new InputAction(nameof(Pan), InputActionType.Value);
            panAction.AddCompositeBinding(TWO_AXIS_COMPOSITE)
                .With(COMPOSITE_UP, PAN_UP_KEY_BINDING)
                .With(COMPOSITE_DOWN, PAN_DOWN_KEY_BINDING)
                .With(COMPOSITE_LEFT, PAN_LEFT_KEY_BINDING)
                .With(COMPOSITE_RIGHT, PAN_RIGHT_KEY_BINDING);
            panAction.AddCompositeBinding(TWO_AXIS_COMPOSITE)
                .With(COMPOSITE_UP, PAN_UP_ARROW_BINDING)
                .With(COMPOSITE_DOWN, PAN_DOWN_ARROW_BINDING)
                .With(COMPOSITE_LEFT, PAN_LEFT_ARROW_BINDING)
                .With(COMPOSITE_RIGHT, PAN_RIGHT_ARROW_BINDING);
            return panAction;
        }

        private static InputAction[] CreatePickBuildingActions()
        {
            InputAction[] pickBuildingActionArray = new InputAction[PICK_BUILDING_BINDINGS.Length];
            for (int i = 0; i < PICK_BUILDING_BINDINGS.Length; i++)
            {
                pickBuildingActionArray[i] = new InputAction(
                    nameof(GetBuildingIndexPickedThisFrame),
                    InputActionType.Button,
                    PICK_BUILDING_BINDINGS[i]);
            }

            return pickBuildingActionArray;
        }

        private InputAction[] CollectAllActions()
        {
            List<InputAction> actionList = new List<InputAction>
            {
                _pointerPositionAction,
                _placeAction,
                _removeAction,
                _zoomAction,
                _panAction,
                _quickSaveAction,
                _quickLoadAction,
                _turnLeftAction,
                _turnRightAction,
                _pauseAction,
            };
            actionList.AddRange(_pickBuildingActionArray);
            return actionList.ToArray();
        }
    }
}
