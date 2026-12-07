using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;

namespace Colony.Game
{
    /// <summary>
    /// Drives the Cinemachine camera that looks down at a point on the build level from a
    /// fixed downward angle. The player moves that point (pan), changes the distance to it
    /// (zoom) and turns the camera around it in quarter turns; Cinemachine moves the real
    /// camera there smoothly.
    /// </summary>
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        private const float TURN_STEP_DEGREES = 90f;
        private const float FULL_TURN_DEGREES = 360f;
        private const float TURN_FINISHED_TOLERANCE_DEGREES = 0.01f;

        [SerializeField] private CinemachineCamera _cinemachineCamera;
        [SerializeField] private CinemachinePositionComposer _positionComposer;
        [SerializeField] private Transform _focusPoint;
        [SerializeField] private float _pitchDegrees = 50f;
        [FormerlySerializedAs("_yawDegrees")]
        [SerializeField] private float _startYawDegrees = 45f;
        [SerializeField] private float _turnSmoothTimeSeconds = 0.3f;
        [SerializeField] private float _startDistanceMetres = 220f;
        [SerializeField] private float _minDistanceMetres = 60f;
        [SerializeField] private float _maxDistanceMetres = 600f;
        [SerializeField] private float _zoomStepMetres = 30f;
        [SerializeField] private float _panSpeedMetresPerSecond = 150f;

        private PrototypeControls _controls;
        private Vector2 _panLimitMetres;
        private float _currentYawDegrees;
        private float _targetYawDegrees;
        private float _turnSpeedDegreesPerSecond;

        /// <param name="controls">Source of pan, zoom and turn input.</param>
        /// <param name="focusHeightMetres">Height of the plane the camera looks at.</param>
        /// <param name="panLimitMetres">
        /// How far from the map centre the looked-at point may move along X and Z.
        /// </param>
        public void Initialize(PrototypeControls controls, float focusHeightMetres, Vector2 panLimitMetres)
        {
            if (!AreReferencesAssigned())
            {
                Debug.LogError(
                    $"{nameof(IsometricCameraRig)}: assign the Cinemachine camera, its position composer " +
                    "and the focus point in the Inspector.",
                    this);
                return;
            }

            _controls = controls;
            _panLimitMetres = panLimitMetres;
            _focusPoint.position = new Vector3(0f, focusHeightMetres, 0f);
            _cinemachineCamera.Follow = _focusPoint;

            _currentYawDegrees = _startYawDegrees;
            _targetYawDegrees = _startYawDegrees;
            _turnSpeedDegreesPerSecond = 0f;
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
            QueueTurn(_controls.TurnDirection);
            Turn(Time.unscaledDeltaTime);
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
        /// -1 moves the camera to its left around the focus point, 1 to its right, 0 does nothing.
        /// </param>
        private void QueueTurn(int turnDirection)
        {
            // The camera sits behind the focus point, so a larger yaw (clockwise seen from above)
            // carries it to its own left: moving left means subtracting a negative direction.
            // Changed on the target, not the current angle, so a key pressed during a turn
            // adds one more quarter turn instead of cutting the first one short.
            _targetYawDegrees -= turnDirection * TURN_STEP_DEGREES;
        }

        private void Turn(float deltaSeconds)
        {
            if (_currentYawDegrees == _targetYawDegrees)
            {
                return;
            }

            // SmoothDamp works like a spring: the turn starts gently, speeds up and slows down
            // before the target, the way Cinemachine's damping eases the camera after a pan.
            // Not SmoothDampAngle: after two quick presses the target is 180° away, and the
            // camera must keep turning the way the player pressed, not pick a side.
            _currentYawDegrees = Mathf.SmoothDamp(
                _currentYawDegrees,
                _targetYawDegrees,
                ref _turnSpeedDegreesPerSecond,
                _turnSmoothTimeSeconds,
                Mathf.Infinity,
                deltaSeconds);

            // A spring only gets closer and closer, so the turn ends once the gap is too small to see.
            if (Mathf.Abs(_targetYawDegrees - _currentYawDegrees) <= TURN_FINISHED_TOLERANCE_DEGREES)
            {
                FinishTurn();
            }

            ApplyYaw();
        }

        private void FinishTurn()
        {
            // Back into 0–360° so the angle does not grow without limit after many turns.
            _currentYawDegrees = Mathf.Repeat(_targetYawDegrees, FULL_TURN_DEGREES);
            _targetYawDegrees = _currentYawDegrees;
            _turnSpeedDegreesPerSecond = 0f;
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
            _focusPoint.position = new Vector3(
                Mathf.Clamp(movedFocusPosition.x, -_panLimitMetres.x, _panLimitMetres.x),
                focusPosition.y,
                Mathf.Clamp(movedFocusPosition.z, -_panLimitMetres.y, _panLimitMetres.y));
        }
    }
}
