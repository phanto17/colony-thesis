using Colony.Data;
using Colony.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Colony.Tests.Project
{
    /// <summary>
    /// Checks, against the real terrain, that the camera limits saved in the main scene keep
    /// the empty space past the map edge out of the picture. A change of the farthest zoom,
    /// the grid size or the terrain can break this without any code changing.
    /// </summary>
    public sealed class CameraViewTests
    {

        // The ground fog material carries the terrain heights as an image, and where that
        // image lies in the world: (lowest X, lowest Z, 1 / width, 1 / depth), in metres.
        private const string HEIGHT_MAP_PROPERTY = "_FogHeightMap";
        private const string HEIGHT_MAP_PLACEMENT_PROPERTY = "_FogHeightRect";

        // The names under which the scene stores the camera rig's numbers.
        private const string PITCH_PROPERTY = "_pitchDegrees";
        private const string MIN_DISTANCE_PROPERTY = "_minDistanceMetres";
        private const string MAX_DISTANCE_PROPERTY = "_maxDistanceMetres";
        private const string FULL_PAN_MAX_DISTANCE_PROPERTY = "_fullPanMaxDistanceMetres";
        private const string PAN_LIMIT_AT_MAX_DISTANCE_PROPERTY = "_panLimitAtMaxDistanceMetres";
        private const string CINEMACHINE_CAMERA_PROPERTY = "_cinemachineCamera";
        private const string LENS_FIELD_OF_VIEW_PROPERTY = "Lens.FieldOfView";

        // The limits are tuned for the common 16:9 screen; a wider screen sees more to the sides.
        private const float SCREEN_ASPECT = 16f / 9f;

        private const float FULL_TURN_DEGREES = 360f;
        private const float CAMERA_DISTANCE_STEP_METRES = 10f;
        private const float CAMERA_TURN_STEP_DEGREES = 15f;

        // Neighbouring heights of the image lie about 2.4 m apart. A much longer step could
        // pass through a thin ridge; a shorter one would only take longer.
        private const float RAY_STEP_METRES = 4f;

        // Points checked across and down the picture, edges and corners included.
        private const int PICTURE_COLUMN_COUNT = 9;
        private const int PICTURE_ROW_COUNT = 7;

        [Test]
        public void MainCamera_EveryAllowedPosition_SeesOnlyTheMap()
        {
            BuildGridSettings gridSettings = AssetDatabase.LoadAssetAtPath<BuildGridSettings>(ProjectAssetPaths.BUILD_GRID_SETTINGS_PATH);
            Assert.That(gridSettings, Is.Not.Null, $"Missing asset: {ProjectAssetPaths.BUILD_GRID_SETTINGS_PATH}");
            TerrainHeights terrainHeights = LoadTerrainHeights();

            Scene mainScenePreview = EditorSceneManager.OpenPreviewScene(ProjectAssetPaths.MAIN_SCENE_PATH);
            try
            {
                using (SerializedObject savedRig = new SerializedObject(FindInScene<IsometricCameraRig>(mainScenePreview)))
                {
                    Camera camera = FindInScene<Camera>(mainScenePreview);
                    camera.aspect = SCREEN_ASPECT;
                    camera.fieldOfView = ReadLensFieldOfViewDegrees(savedRig);

                    string viewPastTheMap = FindViewPastTheMap(camera, savedRig, gridSettings, terrainHeights);

                    Assert.That(viewPastTheMap, Is.Null);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(mainScenePreview);
            }
        }

        /// <returns>A description of the first view that shows empty space, or null if none does.</returns>
        private static string FindViewPastTheMap(
            Camera camera,
            SerializedObject savedRig,
            BuildGridSettings gridSettings,
            TerrainHeights terrainHeights)
        {
            float pitchDegrees = ReadSavedNumber(savedRig, PITCH_PROPERTY);
            float minDistanceMetres = ReadSavedNumber(savedRig, MIN_DISTANCE_PROPERTY);
            float maxDistanceMetres = ReadSavedNumber(savedRig, MAX_DISTANCE_PROPERTY);
            CameraPanRange panRange = new CameraPanRange(
                CameraPanRange.GetFullLimitMetres(gridSettings),
                ReadSavedNumber(savedRig, FULL_PAN_MAX_DISTANCE_PROPERTY),
                maxDistanceMetres,
                ReadSavedNumber(savedRig, PAN_LIMIT_AT_MAX_DISTANCE_PROPERTY));

            int distanceStepCount = Mathf.CeilToInt((maxDistanceMetres - minDistanceMetres) / CAMERA_DISTANCE_STEP_METRES);

            for (int i = 0; i <= distanceStepCount; i++)
            {
                // The last step is cut short, so the farthest zoom itself is always checked.
                float distanceMetres = Mathf.Min(
                    minDistanceMetres + (i * CAMERA_DISTANCE_STEP_METRES),
                    maxDistanceMetres);
                Vector3? focusThatSeesPastTheMap = FindFocusThatSeesPastTheMap(
                    camera,
                    panRange.GetLimitMetres(distanceMetres),
                    gridSettings.BuildLevelHeightMetres,
                    pitchDegrees,
                    distanceMetres,
                    terrainHeights);

                if (focusThatSeesPastTheMap.HasValue)
                {
                    return $"From {distanceMetres} m, looking at {focusThatSeesPastTheMap.Value}, " +
                        "the camera sees past the map.";
                }
            }

            return null;
        }

        /// <summary>
        /// Looks from one distance at the centre, the four sides and the four corners of the
        /// allowed area.
        /// </summary>
        /// <returns>The first looked-at point from which empty space shows, or null if none does.</returns>
        private static Vector3? FindFocusThatSeesPastTheMap(
            Camera camera,
            Vector2 panLimitMetres,
            float focusHeightMetres,
            float pitchDegrees,
            float distanceMetres,
            TerrainHeights terrainHeights)
        {
            for (int sideX = -1; sideX <= 1; sideX++)
            {
                for (int sideZ = -1; sideZ <= 1; sideZ++)
                {
                    Vector3 focusPosition = new Vector3(
                        sideX * panLimitMetres.x,
                        focusHeightMetres,
                        sideZ * panLimitMetres.y);

                    if (!IsMapAllAround(camera, focusPosition, pitchDegrees, distanceMetres, terrainHeights))
                    {
                        return focusPosition;
                    }
                }
            }

            return null;
        }

        private static float ReadSavedNumber(SerializedObject savedRig, string propertyName)
        {
            SerializedProperty property = savedRig.FindProperty(propertyName);
            Assert.That(
                property,
                Is.Not.Null,
                $"The camera rig in {ProjectAssetPaths.MAIN_SCENE_PATH} stores no '{propertyName}'");
            return property.floatValue;
        }

        // The player may turn the camera to any side, so every side is looked from. The camera
        // is a throwaway of the preview scene; it is moved to each side in turn.
        private static bool IsMapAllAround(
            Camera camera,
            Vector3 focusPosition,
            float pitchDegrees,
            float distanceMetres,
            TerrainHeights terrainHeights)
        {
            for (float turnDegrees = 0f; turnDegrees < FULL_TURN_DEGREES; turnDegrees += CAMERA_TURN_STEP_DEGREES)
            {
                // As the camera rig does it: a fixed angle downwards, the camera behind the
                // looked-at point, which stays in the middle of the picture.
                Quaternion rotation = Quaternion.Euler(pitchDegrees, turnDegrees, 0f);
                Vector3 cameraPosition = focusPosition - (rotation * Vector3.forward * distanceMetres);
                camera.transform.SetPositionAndRotation(cameraPosition, rotation);

                if (!IsWholePictureOnTheMap(camera, terrainHeights))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsWholePictureOnTheMap(Camera camera, TerrainHeights terrainHeights)
        {
            for (int column = 0; column < PICTURE_COLUMN_COUNT; column++)
            {
                for (int row = 0; row < PICTURE_ROW_COUNT; row++)
                {
                    // 0 is one edge of the picture and 1 the opposite edge.
                    Vector3 picturePoint = new Vector3(
                        column / (PICTURE_COLUMN_COUNT - 1f),
                        row / (PICTURE_ROW_COUNT - 1f),
                        0f);
                    Ray ray = camera.ViewportPointToRay(picturePoint);

                    if (!terrainHeights.IsReachedBy(ray, camera.farClipPlane, RAY_STEP_METRES))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static float ReadLensFieldOfViewDegrees(SerializedObject savedRig)
        {
            // The test assembly does not reference Cinemachine, so the lens is read as saved data.
            Object cinemachineCamera = savedRig.FindProperty(CINEMACHINE_CAMERA_PROPERTY).objectReferenceValue;
            Assert.That(cinemachineCamera, Is.Not.Null, $"The camera rig in {ProjectAssetPaths.MAIN_SCENE_PATH} has no Cinemachine camera");

            using (SerializedObject savedCamera = new SerializedObject(cinemachineCamera))
            {
                return ReadSavedNumber(savedCamera, LENS_FIELD_OF_VIEW_PROPERTY);
            }
        }

        private static TComponent FindInScene<TComponent>(Scene scene)
            where TComponent : Component
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                TComponent component = rootObject.GetComponentInChildren<TComponent>(includeInactive: true);

                if (component != null)
                {
                    return component;
                }
            }

            Assert.Fail($"No {typeof(TComponent).Name} in {scene.path}");
            return null;
        }

        private static TerrainHeights LoadTerrainHeights()
        {
            Material groundFogMaterial = AssetDatabase.LoadAssetAtPath<Material>(ProjectAssetPaths.MAP_GROUND_FOG_MATERIAL_PATH);
            Assert.That(groundFogMaterial, Is.Not.Null, $"Missing asset: {ProjectAssetPaths.MAP_GROUND_FOG_MATERIAL_PATH}");

            Texture2D heightMap = groundFogMaterial.GetTexture(HEIGHT_MAP_PROPERTY) as Texture2D;
            Assert.That(heightMap, Is.Not.Null, $"No height map in {ProjectAssetPaths.MAP_GROUND_FOG_MATERIAL_PATH}");

            return new TerrainHeights(heightMap, groundFogMaterial.GetVector(HEIGHT_MAP_PLACEMENT_PROPERTY));
        }

        /// <summary>
        /// The terrain as a grid of heights seen from above, read from the height map image.
        /// </summary>
        private sealed class TerrainHeights
        {
            private readonly Color[] _pixelArray;
            private readonly int _columnCount;
            private readonly int _rowCount;
            private readonly Vector2 _lowestCornerMetres;
            private readonly Vector2 _pixelsPerMetre;

            /// <param name="placement">(lowest X, lowest Z, 1 / width, 1 / depth), in metres.</param>
            public TerrainHeights(Texture2D heightMap, Vector4 placement)
            {
                // The image stores one number per point: the height in metres, in the red channel.
                _pixelArray = heightMap.GetPixels();
                _columnCount = heightMap.width;
                _rowCount = heightMap.height;
                _lowestCornerMetres = new Vector2(placement.x, placement.y);
                _pixelsPerMetre = new Vector2(placement.z * _columnCount, placement.w * _rowCount);
            }

            /// <returns>
            /// True when the ray meets the ground within the given length; false when it runs
            /// past the map edge, into the empty space, without meeting it.
            /// </returns>
            public bool IsReachedBy(Ray ray, float rayLengthMetres, float stepMetres)
            {
                for (float travelledMetres = 0f; travelledMetres <= rayLengthMetres; travelledMetres += stepMetres)
                {
                    Vector3 point = ray.GetPoint(travelledMetres);

                    if (TryGetHeightMetres(point.x, point.z, out float groundHeightMetres)
                        && point.y <= groundHeightMetres)
                    {
                        return true;
                    }
                }

                return false;
            }

            private bool TryGetHeightMetres(float worldX, float worldZ, out float heightMetres)
            {
                int column = Mathf.FloorToInt((worldX - _lowestCornerMetres.x) * _pixelsPerMetre.x);
                int row = Mathf.FloorToInt((worldZ - _lowestCornerMetres.y) * _pixelsPerMetre.y);

                if (column < 0 || column >= _columnCount || row < 0 || row >= _rowCount)
                {
                    heightMetres = 0f;
                    return false;
                }

                heightMetres = _pixelArray[(row * _columnCount) + column].r;
                return true;
            }
        }
    }
}
