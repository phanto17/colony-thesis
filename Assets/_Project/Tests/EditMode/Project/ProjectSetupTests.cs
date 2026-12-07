using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.EditorTools;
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
        private const string MAIN_SCENE_PATH = "Assets/_Project/Scenes/Main.unity";
        private const string GAME_DATABASE_PATH = "Assets/_Project/Data/GameDatabase.asset";
        private const string STORAGE_SETTINGS_PATH = "Assets/_Project/Data/StorageSettings.asset";
        private const string ENERGY_SETTINGS_PATH = "Assets/_Project/Data/EnergySettings.asset";
        private const string POPULATION_SETTINGS_PATH = "Assets/_Project/Data/PopulationSettings.asset";
        private const string MAP_LAYOUT_PATH = "Assets/_Project/Data/MapLayout.asset";
        private const string BUILD_GRID_SETTINGS_PATH = "Assets/_Project/Data/BuildGridSettings.asset";
        private const string MAP_OBSTACLE_SETTINGS_PATH = "Assets/_Project/Data/MapObstacleSettings.asset";
        private const string MAP_TERRAIN_MATERIAL_PATH = "Assets/underthedome_map/Materials/MARS_Terrain.mat";
        private const string MAP_ROCK_MATERIAL_PATH = "Assets/underthedome_map/Materials/MARS_Rock.mat";
        private const string MAP_ICE_MATERIAL_PATH = "Assets/underthedome_map/Materials/MARS_Ice.mat";
        private const string MAP_TERRAIN_SHADER_NAME = "Beyond The Dome/Mars Triplanar";
        private const string LIT_SHADER_NAME = "Universal Render Pipeline/Lit";

        // Sand, gravel and rock, each with a colour image and a normal map.
        private const int MAP_TERRAIN_TEXTURE_COUNT = 6;

        // Ice: one colour image and one normal map.
        private const int MAP_ICE_TEXTURE_COUNT = 2;

        [Test]
        public void GameDatabaseAsset_ProjectData_IsValidAndHasBuildings()
        {
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);

            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(database.Validate(), Is.Empty);
            Assert.That(database.Buildings, Is.Not.Empty);
        }

        [Test]
        public void GameDatabaseAsset_ProjectData_HasRecipesAndDeposits()
        {
            GameDatabase database = AssetDatabase.LoadAssetAtPath<GameDatabase>(GAME_DATABASE_PATH);

            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(database.Recipes, Is.Not.Empty);
            Assert.That(database.Deposits, Is.Not.Empty);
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
            BuildGridSettings gridSettings = AssetDatabase.LoadAssetAtPath<BuildGridSettings>(BUILD_GRID_SETTINGS_PATH);

            Assert.That(layout, Is.Not.Null, $"Missing asset: {MAP_LAYOUT_PATH}");
            Assert.That(database, Is.Not.Null, $"Missing asset: {GAME_DATABASE_PATH}");
            Assert.That(gridSettings, Is.Not.Null, $"Missing asset: {BUILD_GRID_SETTINGS_PATH}");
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
        public void SimulationSettingsAsset_ProjectData_OffersNormalDoubleAndTripleSpeed()
        {
            SimulationSettings settings =
                AssetDatabase.LoadAssetAtPath<SimulationSettings>(SIMULATION_SETTINGS_PATH);

            Assert.That(settings, Is.Not.Null, $"Missing asset: {SIMULATION_SETTINGS_PATH}");
            Assert.That(settings.Validate(), Is.Empty);
            Assert.That(settings.GameSpeeds, Is.EqualTo(new[] { 1.0, 2.0, 3.0 }));
        }

        [Test]
        public void BuildScenes_ProjectSettings_MainSceneIsFirstAndOnly()
        {
            EditorBuildSettingsScene[] sceneArray = EditorBuildSettings.scenes;

            Assert.That(sceneArray.Length, Is.EqualTo(1));
            Assert.That(sceneArray[0].path, Is.EqualTo(MAIN_SCENE_PATH));
            Assert.That(sceneArray[0].enabled, Is.True);
        }

        // A material finds its shader and images through the identifiers in their .meta files.
        // If one of those files is lost or regenerated, the link breaks and the map turns pink.
        [TestCase(MAP_TERRAIN_MATERIAL_PATH, MAP_TERRAIN_SHADER_NAME)]
        [TestCase(MAP_ROCK_MATERIAL_PATH, MAP_TERRAIN_SHADER_NAME)]
        [TestCase(MAP_ICE_MATERIAL_PATH, LIT_SHADER_NAME)]
        public void MapMaterial_ProjectArt_UsesItsShader(string materialPath, string shaderName)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            Assert.That(material, Is.Not.Null, $"Missing asset: {materialPath}");
            Assert.That(material.shader.name, Is.EqualTo(shaderName));
        }

        [TestCase(MAP_TERRAIN_MATERIAL_PATH, MAP_TERRAIN_TEXTURE_COUNT)]
        [TestCase(MAP_ROCK_MATERIAL_PATH, MAP_TERRAIN_TEXTURE_COUNT)]
        [TestCase(MAP_ICE_MATERIAL_PATH, MAP_ICE_TEXTURE_COUNT)]
        public void MapMaterial_ProjectArt_HasAllItsTextures(string materialPath, int textureCount)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

            Assert.That(material, Is.Not.Null, $"Missing asset: {materialPath}");
            Assert.That(CountDifferentTextures(material), Is.EqualTo(textureCount));
        }

        // The map is measured in the saved main scene, not in the model file: the scene decides
        // where the map stands and which material each of its meshes wears. A preview scene
        // is loaded beside whatever the Editor has open and changes none of it.
        private static List<RectInt> MeasureObstacleAreasInMainScene(MapObstacleSettings settings)
        {
            Scene mainScenePreview = EditorSceneManager.OpenPreviewScene(MAIN_SCENE_PATH);
            try
            {
                GameObject[] mapCopyArray = PrefabUtility.FindAllInstancesOfPrefab(settings.MapModel, mainScenePreview);
                Assert.That(mapCopyArray, Has.Length.EqualTo(1), $"Copies of the map model in {MAIN_SCENE_PATH}");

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
