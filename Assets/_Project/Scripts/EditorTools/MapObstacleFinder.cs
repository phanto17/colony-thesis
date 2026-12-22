using System;
using System.Collections.Generic;
using Colony.Building;
using Colony.Data;
using UnityEngine;

namespace Colony.EditorTools
{
    /// <summary>
    /// Measures the meshes of a map and works out where buildings cannot stand: every grid
    /// cell in which the ground or a rock rises above the build level, and every cell under
    /// a mesh with an always blocking material.
    /// </summary>
    /// <remarks>
    /// Only the corner points (vertices) of the meshes are measured, not the surfaces between
    /// them. That is enough here: on the map's ground they lie about 1.2 m apart, so a 10 m
    /// cell holds dozens of them.
    /// </remarks>
    public static class MapObstacleFinder
    {
        /// <summary>
        /// Returns the obstacle rectangles (x = first column, y = first row) for the grid in
        /// the settings. The map is measured where it stands: every point is taken at its
        /// position in the world, not in the model file.
        /// </summary>
        public static List<RectInt> FindObstacleAreas(
            GameObject mapRoot,
            BuildGridSettings gridSettings,
            IReadOnlyList<Material> alwaysBlockingMaterialList)
        {
            if (mapRoot == null)
            {
                throw new ArgumentNullException(nameof(mapRoot));
            }

            if (gridSettings == null)
            {
                throw new ArgumentNullException(nameof(gridSettings));
            }

            if (alwaysBlockingMaterialList == null)
            {
                throw new ArgumentNullException(nameof(alwaysBlockingMaterialList));
            }

            // An empty entry would match every mesh that has an empty material slot, and block
            // its cells for no visible reason.
            if (Contains(alwaysBlockingMaterialList, null))
            {
                throw new ArgumentException(
                    "The list of always blocking materials has an empty entry.", nameof(alwaysBlockingMaterialList));
            }

            MapHeightSurvey survey = new MapHeightSurvey(
                gridSettings.CellSizeMetres,
                gridSettings.ColumnCount,
                gridSettings.RowCount);
            MeshFilter[] meshFilterArray = mapRoot.GetComponentsInChildren<MeshFilter>();
            for (int i = 0; i < meshFilterArray.Length; i++)
            {
                RecordMesh(meshFilterArray[i], alwaysBlockingMaterialList, survey);
            }

            return ObstacleRectangles.Merge(survey.FindObstacleCells(gridSettings.BuildLevelHeightMetres));
        }

        private static void RecordMesh(
            MeshFilter meshFilter,
            IReadOnlyList<Material> alwaysBlockingMaterialList,
            MapHeightSurvey survey)
        {
            Mesh mesh = meshFilter.sharedMesh;
            if (mesh == null)
            {
                return;
            }

            bool blocksItsCells = UsesAnyMaterial(meshFilter, alwaysBlockingMaterialList);
            Matrix4x4 localToWorld = meshFilter.transform.localToWorldMatrix;
            Vector3[] vertexArray = mesh.vertices;
            for (int i = 0; i < vertexArray.Length; i++)
            {
                Vector3 worldPosition = localToWorld.MultiplyPoint3x4(vertexArray[i]);
                GroundPoint point = new GroundPoint(worldPosition.x, worldPosition.z);
                survey.RecordPoint(point, worldPosition.y);
                if (blocksItsCells)
                {
                    survey.BlockCellAt(point);
                }
            }
        }

        private static bool UsesAnyMaterial(MeshFilter meshFilter, IReadOnlyList<Material> materialList)
        {
            if (!meshFilter.TryGetComponent(out Renderer renderer))
            {
                return false;
            }

            Material[] usedMaterialArray = renderer.sharedMaterials;
            for (int i = 0; i < usedMaterialArray.Length; i++)
            {
                if (Contains(materialList, usedMaterialArray[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(IReadOnlyList<Material> materialList, Material material)
        {
            for (int i = 0; i < materialList.Count; i++)
            {
                if (materialList[i] == material)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
