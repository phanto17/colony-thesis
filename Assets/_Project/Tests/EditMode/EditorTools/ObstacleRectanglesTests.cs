using System;
using System.Collections.Generic;
using Colony.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Colony.Tests.EditorTools
{
    /// <summary>
    /// Obstacle cells joined into rectangles. Each test draws its cells as text: one string
    /// per row starting with row 0, '#' for an obstacle cell and '.' for a free one.
    /// </summary>
    public sealed class ObstacleRectanglesTests
    {
        private const char OBSTACLE_MARK = '#';

        [Test]
        public void Merge_NoCells_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ObstacleRectangles.Merge(null));
        }

        [Test]
        public void Merge_NoObstacles_ReturnsNoRectangles()
        {
            bool[,] isObstacleByCell = DrawCells(
                "...",
                "...");

            Assert.That(ObstacleRectangles.Merge(isObstacleByCell), Is.Empty);
        }

        [Test]
        public void Merge_OneCell_ReturnsThatCell()
        {
            bool[,] isObstacleByCell = DrawCells(
                "...",
                "..#");

            Assert.That(
                ObstacleRectangles.Merge(isObstacleByCell),
                Is.EqualTo(new[] { new RectInt(2, 1, 1, 1) }));
        }

        [Test]
        public void Merge_RunAlongRow_ReturnsOneRectangle()
        {
            bool[,] isObstacleByCell = DrawCells(
                ".###",
                "....");

            Assert.That(
                ObstacleRectangles.Merge(isObstacleByCell),
                Is.EqualTo(new[] { new RectInt(1, 0, 3, 1) }));
        }

        [Test]
        public void Merge_FullBlock_ReturnsOneRectangle()
        {
            bool[,] isObstacleByCell = DrawCells(
                "....",
                ".##.",
                ".##.",
                ".##.");

            Assert.That(
                ObstacleRectangles.Merge(isObstacleByCell),
                Is.EqualTo(new[] { new RectInt(1, 1, 2, 3) }));
        }

        [Test]
        public void Merge_CellsReachingTheGridEdge_KeepsTheRectangleInside()
        {
            bool[,] isObstacleByCell = DrawCells(
                "..##",
                "..##");

            Assert.That(
                ObstacleRectangles.Merge(isObstacleByCell),
                Is.EqualTo(new[] { new RectInt(2, 0, 2, 2) }));
        }

        [Test]
        public void Merge_LShape_ReturnsTwoRectangles()
        {
            bool[,] isObstacleByCell = DrawCells(
                "#..",
                "###");

            Assert.That(
                ObstacleRectangles.Merge(isObstacleByCell),
                Is.EquivalentTo(new[] { new RectInt(0, 0, 1, 2), new RectInt(1, 1, 2, 1) }));
        }

        [Test]
        public void Merge_CellsTouchingOnlyAtCorners_ReturnsOneRectanglePerCell()
        {
            bool[,] isObstacleByCell = DrawCells(
                "#.",
                ".#");

            Assert.That(ObstacleRectangles.Merge(isObstacleByCell), Has.Count.EqualTo(2));
        }

        [Test]
        public void Merge_ScatteredShapes_CoversEveryObstacleCellOnceAndNoFreeCell()
        {
            bool[,] isObstacleByCell = DrawCells(
                "##..#.",
                "###.#.",
                ".#....",
                ".#.###",
                "...#.#",
                "#..###");

            List<RectInt> rectangleList = ObstacleRectangles.Merge(isObstacleByCell);

            Assert.That(CountCoverByCell(rectangleList, isObstacleByCell), Is.EqualTo(ToCoverCount(isObstacleByCell)));
        }

        [Test]
        public void Merge_AnyCells_LeavesTheInputUnchanged()
        {
            bool[,] isObstacleByCell = DrawCells(
                "##",
                ".#");
            bool[,] cellsBeforeMerge = (bool[,])isObstacleByCell.Clone();

            ObstacleRectangles.Merge(isObstacleByCell);

            Assert.That(isObstacleByCell, Is.EqualTo(cellsBeforeMerge));
        }

        private static bool[,] DrawCells(params string[] rowArray)
        {
            int columnCount = rowArray[0].Length;
            bool[,] isObstacleByCell = new bool[columnCount, rowArray.Length];
            for (int row = 0; row < rowArray.Length; row++)
            {
                for (int column = 0; column < columnCount; column++)
                {
                    isObstacleByCell[column, row] = rowArray[row][column] == OBSTACLE_MARK;
                }
            }

            return isObstacleByCell;
        }

        // How many rectangles cover each cell.
        private static int[,] CountCoverByCell(List<RectInt> rectangleList, bool[,] isObstacleByCell)
        {
            int[,] coverCountByCell = new int[isObstacleByCell.GetLength(0), isObstacleByCell.GetLength(1)];
            foreach (RectInt rectangle in rectangleList)
            {
                foreach (Vector2Int cell in rectangle.allPositionsWithin)
                {
                    coverCountByCell[cell.x, cell.y]++;
                }
            }

            return coverCountByCell;
        }

        // The cover every cell should have: one rectangle on an obstacle cell, none elsewhere.
        private static int[,] ToCoverCount(bool[,] isObstacleByCell)
        {
            int columnCount = isObstacleByCell.GetLength(0);
            int rowCount = isObstacleByCell.GetLength(1);
            int[,] coverCountByCell = new int[columnCount, rowCount];
            for (int column = 0; column < columnCount; column++)
            {
                for (int row = 0; row < rowCount; row++)
                {
                    coverCountByCell[column, row] = isObstacleByCell[column, row] ? 1 : 0;
                }
            }

            return coverCountByCell;
        }
    }
}
