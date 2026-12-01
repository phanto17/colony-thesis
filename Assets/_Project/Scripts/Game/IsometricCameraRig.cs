using Unity.Cinemachine;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// Drives the Cinemachine camera that looks down at a point on the build level from a
    /// fixed angle. The player moves that point (pan) and changes the distance to it (zoom);
    /// Cinemachine moves the real camera there smoothly.
    /// </summary>
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera _cinemachineCamera;
        [SerializeField] private CinemachinePositionComposer _positionComposer;
        [SerializeField] private Transform _focusPoint;
        [SerializeField] private float _pitchDegrees = 50f;
        [SerializeField] private float _yawDegrees = 45f;
        [SerializeField] private float _startDistanceMetres = 220f;
        [SerializeField] private float _minDistanceMetres = 60f;
        [SerializeField] private float _maxDistanceMetres = 600f;
        [SerializeField] private float _zoomStepMetres = 30f;
        [SerializeField] private float _panSpeedMetresPerSecond = 150f;

        private PrototypeControls _controls;
        private Vector2 _panLimitMetres;

        /// <param name="controls">Source of pan and zoom input.</param>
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

            // Without an aim component, Cinemachine keeps the rotation of its own transform,
            // so the angle is set once here and never changes.
            _cinemachineCamera.transform.rotation = Quaternion.Euler(_pitchDegrees, _yawDegrees, 0f);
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
            Zoom(_controls.ZoomDirection);
            Pan(_controls.Pan, Time.unscaledDeltaTime);
        }

        private bool AreReferencesAssigned()
        {
            return _cinemachineCamera != null
                && _positionComposer != null
                && _focusPoint != null;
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
            Quaternion heading = Quaternion.Euler(0f, _yawDegrees, 0f);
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
