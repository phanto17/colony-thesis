using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;

namespace Colony.Game
{
    /// <summary>
    /// Drives the Cinemachine camera that looks down at a point on the build level from a
    /// fixed downward angle. The player moves that point (pan), changes the distance to it
    /// (zoom) and turns the camera around it while a turn key is held; Cinemachine moves the
    /// real camera there smoothly.
    /// </summary>
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        private const float FULL_TURN_DEGREES = 360f;
        private const float TURN_FINISHED_TOLERANCE_DEGREES = 0.01f;

        [SerializeField] private CinemachineCamera _cinemachineCamera;
        [SerializeField] private CinemachinePositionComposer _positionComposer;
        [SerializeField] private Transform _focusPoint;
        [SerializeField] private float _pitchDegrees = 50f;
        [FormerlySerializedAs("_yawDegrees")]
        [SerializeField] private float _startYawDegrees = 45f;
        [SerializeField] private float _heldTurnSpeedDegreesPerSecond = 90f;
        [SerializeField] private float _turnSmoothTimeSeconds = 0.3f;
        [SerializeField] private float _startDistanceMetres = 220f;
        [SerializeField] private float _minDistanceMetres = 60f;
        [SerializeField] private float _maxDistanceMetres = 240f;

        // Up to this distance the player may look anywhere on the grid. From here to the
        // farthest zoom the reach shrinks (see CameraPanRange), down to the value below, so
        // that panning still works at the farthest zoom.
        [SerializeField] private float _fullPanMaxDistanceMetres = 160f;
        [SerializeField] private float _panLimitAtMaxDistanceMetres = 80f;
        [SerializeField] private float _zoomStepMetres = 30f;
        [SerializeField] private float _panSpeedMetresPerSecond = 150f;

        private PrototypeControls _controls;
        private CameraPanRange _panRange;
        private float _currentYawDegrees;
        private float _targetYawDegrees;
        private float _currentTurnSpeedDegreesPerSecond;

        /// <param name="controls">Source of pan, zoom and turn input.</param>
        /// <param name="focusHeightMetres">Height of the plane the camera looks at.</param>
        /// <param name="fullPanLimitMetres">
        /// How far from the map centre the looked-at point may move along X and Z while the
        /// camera is close. A camera farther away gets a smaller reach.
        /// </param>
        public void Initialize(PrototypeControls controls, float focusHeightMetres, Vector2 fullPanLimitMetres)
        {
            if (controls == null)
            {
                throw new ArgumentNullException(nameof(controls));
            }

            if (!AreReferencesAssigned())
            {
                Debug.LogError(
                    $"{nameof(IsometricCameraRig)}: assign the Cinemachine camera, its position composer " +
                    "and the focus point in the Inspector. The camera stays where it is until then.",
                    this);

                // Switched off, so Start does not also report "not initialised" for a rig that
                // was initialised but is missing its references.
                enabled = false;
                return;
            }

            _controls = controls;
            _panRange = new CameraPanRange(
                fullPanLimitMetres,
                _fullPanMaxDistanceMetres,
                _maxDistanceMetres,
                _panLimitAtMaxDistanceMetres);
            _focusPoint.position = new Vector3(0f, focusHeightMetres, 0f);
            _cinemachineCamera.Follow = _focusPoint;

            _currentYawDegrees = _startYawDegrees;
            _targetYawDegrees = _startYawDegrees;
            _currentTurnSpeedDegreesPerSecond = 0f;
            ApplyYaw();
            _positionComposer.CameraDistance = _startDistanceMetres;

            // Start at the target instead of gliding in from wherever the camera was saved.
            _cinemachineCamera.PreviousStateIsValid = false;
        }

        private void Start()
        {
            if (_controls == null)
            {
                Debug.LogError(
                    $"{nameof(IsometricCameraRig)} was not initialised by {nameof(GameBootstrap)}.",
                    this);
                enabled = false;
            }
        }

        // Update, not LateUpdate: the Cinemachine brain moves the camera in LateUpdate and
        // must see this frame's focus point and distance.
        private void Update()
        {
            Turn(_controls.TurnDirection, Time.unscaledDeltaTime);
            Zoom(_controls.ZoomDirection);
            Pan(_controls.Pan, Time.unscaledDeltaTime);
        }

        private bool AreReferencesAssigned()
        {
            return _cinemachineCamera != null
                && _positionComposer != null
                && _focusPoint != null;
        }

        /// <param name="turnDirection">
        /// -1 while the camera should move to its left around the focus point, 1 to its right,
        /// 0 when no turn key is held.
        /// </param>
        private void Turn(int turnDirection, float deltaSeconds)
        {
            MoveTargetYaw(turnDirection, deltaSeconds);
            if (_currentYawDegrees == _targetYawDegrees)
            {
                return;
            }

            // The key moves only the target; the camera follows it like a weight on a spring,
            // so it starts gently, and after the key is released it slows down and stops,
            // the way Cinemachine's damping eases the camera after a pan.
            _currentYawDegrees = Mathf.SmoothDamp(
                _currentYawDegrees,
                _targetYawDegrees,
                ref _currentTurnSpeedDegreesPerSecond,
                _turnSmoothTimeSeconds,
                Mathf.Infinity,
                deltaSeconds);

            // A spring only gets closer and closer, so the turn ends once the gap is too small to see.
            bool isTurnKeyHeld = turnDirection != 0;
            if (!isTurnKeyHeld
                && Mathf.Abs(_targetYawDegrees - _currentYawDegrees) <= TURN_FINISHED_TOLERANCE_DEGREES)
            {
                _currentYawDegrees = _targetYawDegrees;
                _currentTurnSpeedDegreesPerSecond = 0f;
            }

            KeepYawInOneTurn();
            ApplyYaw();
        }

        private void MoveTargetYaw(int turnDirection, float deltaSeconds)
        {
            // The camera sits behind the focus point, so a larger yaw (clockwise seen from above)
            // carries it to its own left: moving left (-1) has to make the yaw larger.
            _targetYawDegrees -= turnDirection * _heldTurnSpeedDegreesPerSecond * deltaSeconds;
        }

        private void KeepYawInOneTurn()
        {
            // Both angles move by the same whole number of full turns, so the gap between them,
            // and the turn in progress, stay the same; only the numbers stop growing.
            float wholeTurnsDegrees = _currentYawDegrees - Mathf.Repeat(_currentYawDegrees, FULL_TURN_DEGREES);
            _currentYawDegrees -= wholeTurnsDegrees;
            _targetYawDegrees -= wholeTurnsDegrees;
        }

        private void ApplyYaw()
        {
            // Without an aim component, Cinemachine keeps the rotation of its own transform,
            // and the position composer places the camera behind the focus point along it.
            _cinemachineCamera.transform.rotation = Quaternion.Euler(_pitchDegrees, _currentYawDegrees, 0f);
        }

        private void Zoom(int zoomDirection)
        {
            _positionComposer.CameraDistance = Mathf.Clamp(
                _positionComposer.CameraDistance - (zoomDirection * _zoomStepMetres),
                _minDistanceMetres,
                _maxDistanceMetres);
        }

        private void Pan(Vector2 panInput, float deltaSeconds)
        {
            // The current angle, so W always moves the view up the screen, even mid-turn.
            Quaternion heading = Quaternion.Euler(0f, _currentYawDegrees, 0f);
            Vector3 direction = heading * new Vector3(panInput.x, 0f, panInput.y);
            Vector3 focusPosition = _focusPoint.position;
            Vector3 movedFocusPosition = focusPosition + (direction * (_panSpeedMetresPerSecond * deltaSeconds));

            // Clamped every frame, also without pan input: zooming out shrinks the reach,
            // and the looked-at point has to follow it back towards the map centre.
            Vector2 panLimitMetres = _panRange.GetLimitMetres(_positionComposer.CameraDistance);
            _focusPoint.position = new Vector3(
                Mathf.Clamp(movedFocusPosition.x, -panLimitMetres.x, panLimitMetres.x),
                focusPosition.y,
                Mathf.Clamp(movedFocusPosition.z, -panLimitMetres.y, panLimitMetres.y));
        }
    }
}
