using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.EditorTools;
using Colony.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Colony.Tests.Project
{
    /// <summary>
    /// Checks the project's own data, settings and art links, which a wrong click in the
    /// Editor can break without any code changing.
    /// </summary>
    public sealed class ProjectSetupTests
    {
        private const string SIMULATION_SETTINGS_PATH = "Assets/_Project/Data/SimulationSettings.asset";
        private const string GAME_DATABASE_PATH = "Assets/_Project/Data/GameDatabase.asset";
        private const string STORAGE_SETTINGS_PATH = "Assets/_Project/Data/StorageSettings.asset";
        private const string ENERGY_SETTINGS_PATH = "Assets/_Project/Data/EnergySettings.asset";
        private const string POPULATION_SETTINGS_PATH = "Assets/_Project/Data/PopulationSettings.asset";
        private const string MAP_LAYOUT_PATH = "Assets/_Project/Data/MapLayout.asset";
        private const string MAP_OBSTACLE_SETTINGS_PATH = "Assets/_Project/Data/MapObstacleSettings.asset";
        private const string MAP_TERRAIN_MATERIAL_PATH = "Assets/underthedome_map/Materials/MARS_Terrain.mat";
        private const string MAP_ROCK_MATERIAL_PATH = "Assets/underthedome_map/Materials/MARS_Rock.mat";
        private const string MAP_ICE_MATERIAL_PATH = "Assets/underthedome_map/Materials/MARS_Ice.mat";
        private const string MAP_SKY_MATERIAL_PATH = "Assets/underthedome_map/Settings/MARS_Sky.mat";
        private const string ATMOSPHERE_PROFILE_PATH = "Assets/underthedome_map/Settings/MARS_Atmosphere_Profile.asset";
        private const string PC_RENDERER_PATH = "Assets/Settings/PC_Renderer.asset";
        private const string MAP_TERRAIN_SHADER_NAME = "Beyond The Dome/Mars Triplanar";
        private const string MAP_SKY_SHADER_NAME = "Beyond The Dome/Mars Dusty Sky";
        private const string MAP_GROUND_FOG_SHADER_NAME = "Hidden/BeyondTheDome/MarsGroundFog";

        // The name under which Unity stores a renderer's list of features. The test assembly
        // does not reference the render pipeline, so the list is read as serialized data.
        private const string RENDERER_FEATURES_PROPERTY = "m_RendererFeatures";

        // The field of each view that makes placeholder boxes, read as serialized data
        // because it is private.
        private const string BOX_MATERIAL_PROPERTY = "_boxMaterial";

        // Sand, gravel and rock, each with a colour image and a normal map.
        private const int MAP_TERRAIN_TEXTURE_COUNT = 6;

        // Ice: one colour image and one normal map.
        private const int MAP_ICE_TEXTURE_COUNT = 2;

        // Ground fog: the baked height map of the terrain.
        private const int MAP_GROUND_FOG_TEXTURE_COUNT = 1;

        [Test]
        public void GameDatabaseAsset_ProjectData_IsValid()
        {
            Assert.That(LoadGameDatabase().Validate(), Is.Empty);
        }

        [Test]
        public void GameDatabaseAsset_ProjectData_HasBuildings()
        {
            Assert.That(LoadGameDatabase().Buildings, Is.Not.Empty);
        }

        [Test]
        public void GameDatabaseAsset_ProjectData_HasRecipes()
        {
            Assert.That(LoadGameDatabase().Recipes, Is.Not.Empty);
        }

        [Test]
        public void GameDatabaseAsset_ProjectData_HasDeposits()
        {
            Assert.That(LoadGameDatabase().Deposits, Is.Not.Empty);
        }

        [Test]
        public void BuildGridSettingsAsset_ProjectData_IsValid()
        {
            BuildGridSettings gridSettings =
                AssetDatabase.LoadAssetAtPath<BuildGridSettings>(ProjectAssetPaths.BUILD_GRID_SETTINGS_PATH);

            Assert.That(gridSettings, Is.Not.Null, $"Missing asset: {ProjectAssetPaths.BUILD_GRID_SETTINGS_PATH}");
            Assert.That(gridSettings.Validate(), Is.Empty);
        }

        [Test]
        public void StorageSettingsAsset_ProjectData_IsValidForTheGameDatabase()
        {
            StorageSettings settings = AssetDatabase.LoadAssetAtPath<StorageSettings>(STORAGE_SETTINGS_PATH);
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {STORAGE_SETTINGS_PATH}");
            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(settings.Validate(database.Resources), Is.Empty);
        }

        [Test]
        public void EnergySettingsAsset_ProjectData_IsValidForTheGameDatabaseAndStorage()
        {
            EnergySettings settings = AssetDatabase.LoadAssetAtPath<EnergySettings>(ENERGY_SETTINGS_PATH);
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);
            StorageSettings storageSettings = AssetDatabase.LoadAssetAtPath<StorageSettings>(STORAGE_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {ENERGY_SETTINGS_PATH}");
            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(storageSettings, Is.Not.Null, $"Missing asset: {STORAGE_SETTINGS_PATH}");
            Assert.That(settings.Validate(database.Resources, storageSettings), Is.Empty);
        }

        [Test]
        public void PopulationSettingsAsset_ProjectData_IsValidForTheGameDatabase()
        {
            PopulationSettings settings = AssetDatabase.LoadAssetAtPath<PopulationSettings>(POPULATION_SETTINGS_PATH);
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {POPULATION_SETTINGS_PATH}");
            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(settings.Validate(database.Resources), Is.Empty);
        }

        [Test]
        public void MapLayoutAsset_ProjectData_IsValidForTheGameDatabaseAndGrid()
        {
            MapLayout layout = AssetDatabase.LoadAssetAtPath<MapLayout>(MAP_LAYOUT_PATH);
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);
            BuildGridSettings gridSettings = AssetDatabase.LoadAssetAtPath<BuildGridSettings>(ProjectAssetPaths.BUILD_GRID_SETTINGS_PATH);

            Assert.That(layout, Is.Not.Null, $"Missing asset: {MAP_LAYOUT_PATH}");
            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(gridSettings, Is.Not.Null, $"Missing asset: {ProjectAssetPaths.BUILD_GRID_SETTINGS_PATH}");
            Assert.That(layout.Validate(database, gridSettings), Is.Empty);
        }

        [Test]
        public void MapObstacleSettingsAsset_ProjectData_HasEveryReference()
        {
            MapObstacleSettings settings = LoadMapObstacleSettings();

            Assert.That(settings.Validate(), Is.Empty);
        }

        // Fails when the map model, its place in the main scene, the grid or the build level
        // changed and nobody ran Tools > Colony > Mark Obstacles From Map afterwards.
        [Test]
        public void MapLayoutAsset_ProjectData_ObstaclesMatchTheMapInTheMainScene()
        {
            MapObstacleSettings settings = LoadMapObstacleSettings();

            List<RectInt> measuredObstacleAreaList = MeasureObstacleAreasInMainScene(settings);

            Assert.That(settings.MapLayout.ObstacleAreas, Is.EqualTo(measuredObstacleAreaList));
        }

        [Test]
        public void SimulationSettingsAsset_ProjectData_CreatesSimulation()
        {
            SimulationSettings settings =
                AssetDatabase.LoadAssetAtPath<SimulationSettings>(SIMULATION_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {SIMULATION_SETTINGS_PATH}");
            Assert.DoesNotThrow(() => new Simulation(dayLengthSeconds: settings.DayLengthSeconds));
        }

        [Test]
        public void SimulationSettingsAsset_ProjectData_IsValid()
        {
            SimulationSettings settings =
                AssetDatabase.LoadAssetAtPath<SimulationSettings>(SIMULATION_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {SIMULATION_SETTINGS_PATH}");
            Assert.That(settings.Validate(), Is.Empty);
        }

        // The speeds decided on 2026-12-07; the asset stores them under a field name that a
        // rename in code must carry over.
        [Test]
        public void SimulationSettingsAsset_ProjectData_OffersNormalDoubleAndTripleSpeed()
        {
            SimulationSettings settings =
                AssetDatabase.LoadAssetAtPath<SimulationSettings>(SIMULATION_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {SIMULATION_SETTINGS_PATH}");
            Assert.That(settings.GameSpeeds, Is.EqualTo(new[] { 1.0, 2.0, 3.0 }));
        }

        [Test]
        public void BuildScenes_ProjectSettings_MainSceneIsFirstAndOnly()
        {
            EditorBuildSettingsScene[] sceneArray = EditorBuildSettings.scenes;

            Assert.That(sceneArray.Length, Is.EqualTo(1));
            Assert.That(sceneArray[0].path, Is.EqualTo(ProjectAssetPaths.MAIN_SCENE_PATH));
            Assert.That(sceneArray[0].enabled, Is.True);
        }

        // A material finds its shader and images through the identifiers in their .meta files.
        // If one of those files is lost or regenerated, the link breaks and the map turns pink.
        [TestCase(MAP_TERRAIN_MATERIAL_PATH, MAP_TERRAIN_SHADER_NAME)]
        [TestCase(MAP_ROCK_MATERIAL_PATH, MAP_TERRAIN_SHADER_NAME)]
        [TestCase(MAP_ICE_MATERIAL_PATH, TestMaterials.LIT_SHADER_NAME)]
        [TestCase(MAP_SKY_MATERIAL_PATH, MAP_SKY_SHADER_NAME)]
        [TestCase(ProjectAssetPaths.MAP_GROUND_FOG_MATERIAL_PATH, MAP_GROUND_FOG_SHADER_NAME)]
        public void MapMaterial_ProjectArt_UsesItsShader(string materialPath, string shaderName)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            Assert.That(material, Is.Not.Null, $"Missing asset: {materialPath}");
            Assert.That(material.shader.name, Is.EqualTo(shaderName));
        }

        [TestCase(MAP_TERRAIN_MATERIAL_PATH, MAP_TERRAIN_TEXTURE_COUNT)]
        [TestCase(MAP_ROCK_MATERIAL_PATH, MAP_TERRAIN_TEXTURE_COUNT)]
        [TestCase(MAP_ICE_MATERIAL_PATH, MAP_ICE_TEXTURE_COUNT)]
        [TestCase(ProjectAssetPaths.MAP_GROUND_FOG_MATERIAL_PATH, MAP_GROUND_FOG_TEXTURE_COUNT)]
        public void MapMaterial_ProjectArt_HasAllItsTextures(string materialPath, int textureCount)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            Assert.That(material, Is.Not.Null, $"Missing asset: {materialPath}");
            Assert.That(CountDifferentTextures(material), Is.EqualTo(textureCount));
        }

        // A renderer feature whose script is gone (for example the fog package was removed)
        // stays in the list as an empty entry, and the effect silently stops being drawn.
        [Test]
        public void PcRenderer_ProjectSettings_HasNoMissingRendererFeature()
        {
            Object renderer = AssetDatabase.LoadMainAssetAtPath(PC_RENDERER_PATH);
            Assert.That(renderer, Is.Not.Null, $"Missing asset: {PC_RENDERER_PATH}");

            using (SerializedObject savedRenderer = new SerializedObject(renderer))
            {
                SerializedProperty featureList = savedRenderer.FindProperty(RENDERER_FEATURES_PROPERTY);
                Assert.That(featureList, Is.Not.Null, $"No {RENDERER_FEATURES_PROPERTY} in {PC_RENDERER_PATH}");

                for (int i = 0; i < featureList.arraySize; i++)
                {
                    Object feature = featureList.GetArrayElementAtIndex(i).objectReferenceValue;

                    Assert.That(feature, Is.Not.Null, $"Renderer feature {i} of {PC_RENDERER_PATH} is missing");
                }
            }
        }

        // The profile file holds the profile and one object per effect. An effect whose
        // script is gone loads as nothing.
        [Test]
        public void AtmosphereProfile_ProjectArt_HasNoMissingEffect()
        {
            Object profile = AssetDatabase.LoadMainAssetAtPath(ATMOSPHERE_PROFILE_PATH);
            Object[] profilePartArray = AssetDatabase.LoadAllAssetsAtPath(ATMOSPHERE_PROFILE_PATH);

            Assert.That(profile, Is.Not.Null, $"Missing asset: {ATMOSPHERE_PROFILE_PATH}");
            Assert.That(profilePartArray, Has.None.Null);
        }

        [Test]
        public void MainScene_ProjectScene_HasNoMissingScripts()
        {
            Assert.That(CountMissingScriptsInMainScene(), Is.Zero);
        }

        // A box made while the game runs would otherwise get the render pipeline's default
        // material, which exists only in the Editor: in a built game the box is drawn pink.
        [TestCase(typeof(BuildingPlacementController))]
        [TestCase(typeof(PlacedBuildingsView))]
        [TestCase(typeof(GroundFeaturesView))]
        public void PlaceholderBoxView_MainScene_HasLitBoxMaterial(System.Type viewType)
        {
            Material boxMaterial = ReadBoxMaterialInMainScene(viewType);

            Assert.That(boxMaterial, Is.Not.Null, $"{viewType.Name} in {ProjectAssetPaths.MAIN_SCENE_PATH} has no box material");
            Assert.That(boxMaterial.shader.name, Is.EqualTo(TestMaterials.LIT_SHADER_NAME));
        }

        // The map is measured in the saved main scene, not in the model file: the scene decides
        // where the map stands and which material each of its meshes wears. A preview scene
        // is loaded beside whatever the Editor has open and changes none of it.
        private static List<RectInt> MeasureObstacleAreasInMainScene(MapObstacleSettings settings)
        {
            Scene mainScenePreview = EditorSceneManager.OpenPreviewScene(ProjectAssetPaths.MAIN_SCENE_PATH);
            try
            {
                GameObject[] mapCopyArray = PrefabUtility.FindAllInstancesOfPrefab(settings.MapModel, mainScenePreview);
                Assert.That(mapCopyArray, Has.Length.EqualTo(1), $"Copies of the map model in {ProjectAssetPaths.MAIN_SCENE_PATH}");

                return MapObstacleFinder.FindObstacleAreas(
                    mapCopyArray[0],
                    settings.BuildGridSettings,
                    settings.AlwaysBlockingMaterials);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(mainScenePreview);
            }
        }

        private static int CountMissingScriptsInMainScene()
        {
            Scene mainScenePreview = EditorSceneManager.OpenPreviewScene(ProjectAssetPaths.MAIN_SCENE_PATH);
            try
            {
                int missingScriptCount = 0;

                foreach (GameObject rootObject in mainScenePreview.GetRootGameObjects())
                {
                    foreach (Transform objectTransform in rootObject.GetComponentsInChildren<Transform>(includeInactive: true))
                    {
                        missingScriptCount +=
                            GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(objectTransform.gameObject);
                    }
                }

                return missingScriptCount;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(mainScenePreview);
            }
        }

        private static Material ReadBoxMaterialInMainScene(System.Type viewType)
        {
            Scene mainScenePreview = EditorSceneManager.OpenPreviewScene(ProjectAssetPaths.MAIN_SCENE_PATH);
            try
            {
                List<Component> viewList = new List<Component>();

                foreach (GameObject rootObject in mainScenePreview.GetRootGameObjects())
                {
                    viewList.AddRange(rootObject.GetComponentsInChildren(viewType, includeInactive: true));
                }

                Assert.That(viewList, Has.Count.EqualTo(1), $"Copies of {viewType.Name} in {ProjectAssetPaths.MAIN_SCENE_PATH}");

                using (SerializedObject savedView = new SerializedObject(viewList[0]))
                {
                    SerializedProperty boxMaterialProperty = savedView.FindProperty(BOX_MATERIAL_PROPERTY);
                    Assert.That(boxMaterialProperty, Is.Not.Null, $"No {BOX_MATERIAL_PROPERTY} in {viewType.Name}");

                    return boxMaterialProperty.objectReferenceValue as Material;
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(mainScenePreview);
            }
        }

        private static GameDatabase LoadGameDatabase()
        {
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);

            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            return database;
        }

        private static MapObstacleSettings LoadMapObstacleSettings()
        {
            MapObstacleSettings settings = AssetDatabase.LoadAssetAtPath<MapObstacleSettings>(MAP_OBSTACLE_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {MAP_OBSTACLE_SETTINGS_PATH}");
            return settings;
        }

        // Counts images, not slots: Unity's Lit shader keeps the colour image in two slots.
        private static int CountDifferentTextures(Material material)
        {
            HashSet<Texture> textureSet = new HashSet<Texture>();

            foreach (int texturePropertyId in material.GetTexturePropertyNameIDs())
            {
                Texture texture = material.GetTexture(texturePropertyId);

                if (texture != null)
                {
                    textureSet.Add(texture);
                }
            }

            return textureSet.Count;
        }
    }
}
