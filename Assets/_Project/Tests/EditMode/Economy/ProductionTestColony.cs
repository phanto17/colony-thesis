using System.Collections.Generic;
using Colony.Core;
using Colony.Data;
using Colony.Economy;
using UnityEngine;

namespace Colony.Tests.Economy
{
    /// <summary>
    /// A small colony for the production tests: storage with Iron, Steel and Energy, a power
    /// balance and a production system, both added to a simulation with 0.1 s ticks. The Steel
    /// recipe takes 2 Iron and makes 1 Steel in 10 s, which is 100 ticks. Destroy it after
    /// each test.
    /// </summary>
    internal sealed class ProductionTestColony
    {
        public const double TICK_SECONDS = 0.1;
        public const int STEEL_TICKS = 100;
        public const int IRON_PER_STEEL = 2;
        public const int IRON_CAPACITY = 100;
        public const int STEEL_CAPACITY = 10;
        public const int ENERGY_CAPACITY = 100;
        public const int RESTART_ENERGY_AMOUNT = 1;

        private const double DAY_LENGTH_SECONDS = 240.0;
        private const float STEEL_SECONDS = 10f;
        private const float SUNRISE_HOUR = 6f;
        private const float SUNSET_HOUR = 18f;
        private const int NO_WIND_PERCENT = 0;

        private readonly List<Object> _createdObjectList = new List<Object>();

        public ProductionTestColony(int startingIron)
        {
            Iron = Track(ResourceDefinition.CreateForTests("iron", ResourceCategory.Item));
            Steel = Track(ResourceDefinition.CreateForTests("steel", ResourceCategory.Item));
            Energy = Track(ResourceDefinition.CreateForTests("energy", ResourceCategory.Energy));
            SteelRecipe = CreateRecipe("steel", IRON_PER_STEEL, STEEL_SECONDS);

            Simulation = new Simulation(TICK_SECONDS, DAY_LENGTH_SECONDS);
            StorageSettings storageSettings = Track(StorageSettings.CreateForTests(new[]
            {
                new ResourceAmount(Iron, IRON_CAPACITY),
                new ResourceAmount(Steel, STEEL_CAPACITY),
                new ResourceAmount(Energy, ENERGY_CAPACITY),
            }));
            Storage = new GlobalStorage(new[] { Iron, Steel, Energy }, storageSettings, Simulation.EventBus);
            Storage.Add(Iron, startingIron);

            EnergySettings energySettings = Track(EnergySettings.CreateForTests(
                Energy, SUNRISE_HOUR, SUNSET_HOUR, NO_WIND_PERCENT, RESTART_ENERGY_AMOUNT));
            Power = new PowerSystem(Storage, energySettings, Simulation.EventBus, TICK_SECONDS);
            Production = new ProductionSystem(Storage, Power, TICK_SECONDS);
            Simulation.AddSystem(Power);
            Simulation.AddSystem(Production);
        }

        public ResourceDefinition Iron { get; }

        public ResourceDefinition Steel { get; }

        public ResourceDefinition Energy { get; }

        public RecipeDefinition SteelRecipe { get; }

        public Simulation Simulation { get; }

        public GlobalStorage Storage { get; }

        public PowerSystem Power { get; }

        public ProductionSystem Production { get; }

        /// <summary>A recipe that takes Iron and makes 1 Steel.</summary>
        public RecipeDefinition CreateRecipe(string id, int ironNeeded, float durationSeconds)
        {
            return Track(RecipeDefinition.CreateForTests(
                id,
                new[] { new ResourceAmount(Iron, ironNeeded) },
                new[] { new ResourceAmount(Steel, 1) },
                durationSeconds));
        }

        /// <summary>A queue with the given slots, already running.</summary>
        public ProductionQueue AddQueue(int slotCount)
        {
            ProductionQueue queue = Production.CreateQueue(slotCount);
            Production.AddQueue(queue);
            return queue;
        }

        /// <summary>
        /// Adds a building that uses 1 energy per second while storage holds none, so the colony
        /// loses power on the tick its first whole unit is due (the 10th tick from now).
        /// Returns it, so a test can take it away again.
        /// </summary>
        public BuildingDefinition AddEnergyUserWithNoReserve()
        {
            BuildingDefinition energyUser = Track(BuildingDefinition.CreateForTests("energy-user", 1, 1));
            energyUser.SetCrewAndEnergyForTests(crewRequired: 0, energyUsePerSecond: 1, energyProductionPerSecond: 0);
            Power.AddBuilding(energyUser);
            return energyUser;
        }

        public void DestroyAll()
        {
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
