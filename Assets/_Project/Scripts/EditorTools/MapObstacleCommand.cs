using System;
using System.Collections.Generic;
using Colony.Data;
using UnityEditor;
using UnityEngine;

namespace Colony.EditorTools
{
    /// <summary>
    /// The menu command Tools > Colony > Mark Obstacles From Map. It measures the map in the
    /// open scene and writes the obstacle rectangles into the map layout, so the obstacles
    /// in the data match the rocks, craters and high ground the player sees. Run it again
    /// whenever the map model, the grid or the build level changes.
    /// </summary>
    public static class MapObstacleCommand
    {
        private const string COMMAND_NAME = "Mark Obstacles From Map";
        private const string MENU_PATH = "Tools/Colony/" + COMMAND_NAME;
        private const string SETTINGS_SEARCH_FILTER = "t:" + nameof(MapObstacleSettings);
        private const int EXACTLY_ONE = 1;

        [MenuItem(MENU_PATH)]
        private static void MarkObstaclesFromOpenScene()
        {
            if (!TryFindSettings(out MapObstacleSettings settings) || !AreSettingsComplete(settings))
            {
                return;
            }

            if (!TryFindMapInOpenScene(settings.MapModel, out GameObject mapRoot))
            {
                return;
            }

            List<RectInt> obstacleAreaList = MapObstacleFinder.FindObstacleAreas(
                mapRoot,
                settings.BuildGridSettings,
                settings.AlwaysBlockingMaterials);
            WriteObstacleAreas(settings.MapLayout, obstacleAreaList);
            ReportResult(settings, obstacleAreaList);
        }

        private static bool TryFindSettings(out MapObstacleSettings settings)
        {
            settings = null;
            string[] settingsGuidArray = AssetDatabase.FindAssets(SETTINGS_SEARCH_FILTER);
            if (settingsGuidArray.Length != EXACTLY_ONE)
            {
                Debug.LogError(
                    $"{MENU_PATH}: the project must hold exactly one {nameof(MapObstacleSettings)} asset, " +
                    $"but it holds {settingsGuidArray.Length}.");
                return false;
            }

            string settingsPath = AssetDatabase.GUIDToAssetPath(settingsGuidArray[0]);
            settings = AssetDatabase.LoadAssetAtPath<MapObstacleSettings>(settingsPath);
            return true;
        }

        // Says in the Console which references are still empty, so the command never starts
        // measuring with half of its settings.
        private static bool AreSettingsComplete(MapObstacleSettings settings)
        {
            IReadOnlyList<string> problemList = settings.Validate();
            if (problemList.Count == 0)
            {
                return true;
            }

            Debug.LogError(
                $"{MENU_PATH}: fill in {AssetDatabase.GetAssetPath(settings)} first.{Environment.NewLine}" +
                string.Join(Environment.NewLine, problemList),
                settings);
            return false;
        }

        // The map in the scene is recognised as a copy of the model named in the settings,
        // not by its name, so renaming the object in the Hierarchy cannot break the command.
        private static bool TryFindMapInOpenScene(GameObject mapModel, out GameObject mapRoot)
        {
            GameObject[] mapInstanceArray = PrefabUtility.FindAllInstancesOfPrefab(mapModel);
            if (mapInstanceArray.Length != EXACTLY_ONE)
            {
                Debug.LogError(
                    $"{MENU_PATH}: the open scene must hold exactly one copy of the map model " +
                    $"'{mapModel.name}', but it holds {mapInstanceArray.Length}. Open the main scene first.",
                    mapModel);
                mapRoot = null;
                return false;
            }

            mapRoot = mapInstanceArray[0];
            return true;
        }

        private static void WriteObstacleAreas(MapLayout layout, List<RectInt> obstacleAreaList)
        {
            Undo.RecordObject(layout, COMMAND_NAME);
            layout.ReplaceObstacleAreas(obstacleAreaList);
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssetIfDirty(layout);
        }

        private static void ReportResult(MapObstacleSettings settings, List<RectInt> obstacleAreaList)
        {
            MapLayout layout = settings.MapLayout;
            Debug.Log(
                $"{MENU_PATH}: {CountCells(obstacleAreaList)} obstacle cells in {obstacleAreaList.Count} " +
                $"rectangles written to {AssetDatabase.GetAssetPath(layout)}.",
                layout);

            IReadOnlyList<string> problemList = layout.Validate(settings.GameDatabase, settings.BuildGridSettings);
            if (problemList.Count > 0)
            {
                Debug.LogError(
                    $"{MENU_PATH}: the map layout now has {problemList.Count} problem(s), for example a " +
                    $"deposit lying on a new obstacle. Fix them in the asset:{Environment.NewLine}" +
                    string.Join(Environment.NewLine, problemList),
                    layout);
            }
        }

        private static int CountCells(List<RectInt> areaList)
        {
            int cellCount = 0;
            for (int i = 0; i < areaList.Count; i++)
            {
                cellCount += areaList[i].width * areaList[i].height;
            }

            return cellCount;
        }
    }
}
