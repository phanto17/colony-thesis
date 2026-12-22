using System;
using System.Collections.Generic;
using Colony.Building;
using NUnit.Framework;

namespace Colony.Tests.Building
{
    /// <summary>
    /// Checks that a saved registry state keeps its own copy of the buildings it was given.
    /// </summary>
    public sealed class BuildingRegistryStateTests
    {
        [Test]
        public void Constructor_WithoutAList_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BuildingRegistryState(null));
        }

        [Test]
        public void Constructor_ThenChangingTheList_LeavesTheStateUnchanged()
        {
            // The state does not look at the definition, so an entry without one is enough here.
            List<PlacedBuildingState> entryList = new List<PlacedBuildingState>
            {
                new PlacedBuildingState(definition: null, new GridCell(0, 0)),
            };
            BuildingRegistryState state = new BuildingRegistryState(entryList);

            entryList.Clear();

            Assert.That(state.PlacedBuildings.Count, Is.EqualTo(1));
        }
    }
}
