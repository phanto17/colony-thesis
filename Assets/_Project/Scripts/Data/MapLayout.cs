using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Where the obstacles and deposits lie on the building grid, placed by hand in the
    /// Inspector (decided 2026-12-03). Buildings may not stand on obstacles; mining drills
    /// stand only on their deposit (GDD section 3).
    /// </summary>
    [CreateAssetMenu(fileName = "MapLayout", menuName = "Colony/Map Layout")]
    public sealed class MapLayout : ScriptableObject
    {
        private const int MIN_AREA_SIDE_CELLS = 1;
        private const string OBSTACLE_LABEL = "Obstacle";
        private const string DEPOSIT_LABEL = "Deposit placement";

        [Tooltip("Rectangles of cells no building may cover: x = first column, y = first row.")]
        [SerializeField] private RectInt[] _obstacleAreaArray = Array.Empty<RectInt>();

        [SerializeField] private DepositPlacement[] _depositPlacementArray = Array.Empty<DepositPlacement>();

        /// <summary>Rectangles of cells no building may cover.</summary>
        public IReadOnlyList<RectInt> ObstacleAreas => _obstacleAreaArray;

        public IReadOnlyList<DepositPlacement> DepositPlacements => _depositPlacementArray;

        /// <summary>
        /// Checks the layout against the game database and the grid size and describes every
        /// problem found, one sentence each: an empty rectangle, a rectangle outside the grid,
        /// a missing or unknown deposit, two entries on the same cell. An empty list means the
        /// layout is valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate(GameDatabase database, BuildGridSettings gridSettings)
        {
            if (database == null)
            {
                throw new ArgumentNullException(nameof(database));
            }

            if (gridSettings == null)
            {
                throw new ArgumentNullException(nameof(gridSettings));
            }

            List<string> problemList = new List<string>();
            List<LabelledArea> validAreaList = new List<LabelledArea>();
            CollectObstacleAreas(gridSettings, validAreaList, problemList);
            CollectDepositAreas(database, gridSettings, validAreaList, problemList);
            ReportOverlaps(validAreaList, problemList);
            return problemList;
        }

        /// <summary>
        /// Replaces every obstacle rectangle. Only the Editor tool that marks obstacles from
        /// the map calls this; the game itself never changes a layout.
        /// </summary>
        internal void ReplaceObstacleAreas(IReadOnlyList<RectInt> obstacleAreaList)
        {
            if (obstacleAreaList == null)
            {
                throw new ArgumentNullException(nameof(obstacleAreaList));
            }

            RectInt[] obstacleAreaArray = new RectInt[obstacleAreaList.Count];
            for (int i = 0; i < obstacleAreaArray.Length; i++)
            {
                obstacleAreaArray[i] = obstacleAreaList[i];
            }

            _obstacleAreaArray = obstacleAreaArray;
        }

        internal static MapLayout CreateForTests(
            RectInt[] obstacleAreaArray,
            DepositPlacement[] depositPlacementArray)
        {
            MapLayout layout = CreateInstance<MapLayout>();
            layout._obstacleAreaArray = obstacleAreaArray ?? Array.Empty<RectInt>();
            layout._depositPlacementArray = depositPlacementArray ?? Array.Empty<DepositPlacement>();
            return layout;
        }

        // Reports a rectangle that is empty or reaches past the grid. Returns whether the
        // rectangle is usable, so only usable ones are checked for overlaps.
        private static bool CheckArea(
            string label,
            RectInt area,
            BuildGridSettings gridSettings,
            List<string> problemList)
        {
            if (area.width < MIN_AREA_SIDE_CELLS || area.height < MIN_AREA_SIDE_CELLS)
            {
                problemList.Add(
                    $"{label}: the rectangle is {area.width} × {area.height} cells; both sides " +
                    $"must be at least {MIN_AREA_SIDE_CELLS}.");
                return false;
            }

            bool isInsideGrid = area.xMin >= 0
                && area.yMin >= 0
                && area.xMax <= gridSettings.ColumnCount
                && area.yMax <= gridSettings.RowCount;
            if (!isInsideGrid)
            {
                problemList.Add(
                    $"{label}: the rectangle {DescribeArea(area)} reaches outside the " +
                    $"{gridSettings.ColumnCount} × {gridSettings.RowCount} grid.");
                return false;
            }

            return true;
        }

        // Every pair is compared once. The layout is checked once before the game starts, so
        // the simple comparison of all pairs is fast enough.
        private static void ReportOverlaps(List<LabelledArea> areaList, List<string> problemList)
        {
            for (int i = 0; i < areaList.Count; i++)
            {
                for (int j = i + 1; j < areaList.Count; j++)
                {
                    if (areaList[i].Area.Overlaps(areaList[j].Area))
                    {
                        problemList.Add(
                            $"{areaList[i].Label} and {areaList[j].Label.ToLowerInvariant()} " +
                            "cover the same cells.");
                    }
                }
            }
        }

        private static string DescribeArea(RectInt area)
        {
            return $"from column {area.xMin}, row {area.yMin}, {area.width} × {area.height} cells,";
        }

        private void CollectObstacleAreas(
            BuildGridSettings gridSettings,
            List<LabelledArea> validAreaList,
            List<string> problemList)
        {
            for (int i = 0; i < _obstacleAreaArray.Length; i++)
            {
                string label = $"{OBSTACLE_LABEL} {i + 1}";
                RectInt area = _obstacleAreaArray[i];
                if (CheckArea(label, area, gridSettings, problemList))
                {
                    validAreaList.Add(new LabelledArea(label, area));
                }
            }
        }

        private void CollectDepositAreas(
            GameDatabase database,
            BuildGridSettings gridSettings,
            List<LabelledArea> validAreaList,
            List<string> problemList)
        {
            for (int i = 0; i < _depositPlacementArray.Length; i++)
            {
                string label = $"{DEPOSIT_LABEL} {i + 1}";
                DepositPlacement placement = _depositPlacementArray[i];
                CheckDeposit(label, placement.Deposit, database, problemList);
                if (CheckArea(label, placement.Cells, gridSettings, problemList))
                {
                    validAreaList.Add(new LabelledArea(label, placement.Cells));
                }
            }
        }

        private static void CheckDeposit(
            string label,
            DepositDefinition deposit,
            GameDatabase database,
            List<string> problemList)
        {
            if (deposit == null)
            {
                problemList.Add($"{label}: no deposit is chosen.");
                return;
            }

            if (!Contains(database.Deposits, deposit))
            {
                problemList.Add($"{label}: the deposit '{deposit.name}' is not in the game database.");
            }
        }

        private static bool Contains(IReadOnlyList<DepositDefinition> depositList, DepositDefinition deposit)
        {
            for (int i = 0; i < depositList.Count; i++)
            {
                if (depositList[i] == deposit)
                {
                    return true;
                }
            }

            return false;
        }

        private readonly struct LabelledArea
        {
            public LabelledArea(string label, RectInt area)
            {
                Label = label;
                Area = area;
            }

            public string Label { get; }

            public RectInt Area { get; }
        }
    }
}
