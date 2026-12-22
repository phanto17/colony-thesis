using System;
using Colony.Data;
using Colony.Economy;
using Colony.Tests.Data;
using Colony.UI;
using NUnit.Framework;

namespace Colony.Tests.UI
{
    /// <summary>
    /// Checks the wording of the factory panel: title, recipes, slots, orders and the warning line.
    /// </summary>
    public sealed class FactoryPanelTextTests
    {
        private readonly DataTestObjects _testObjects = new DataTestObjects();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
        }

        [Test]
        public void FormatTitle_NameAndLevel_ShowsBoth()
        {
            Assert.That(FactoryPanelText.FormatTitle("Factory", 1), Is.EqualTo("Factory · level 1"));
        }

        [Test]
        public void FormatRecipe_OneInputAndOutput_ShowsAmountsAndSeconds()
        {
            RecipeDefinition recipe = CreateSteelRecipe(durationSeconds: 10f);

            Assert.That(FactoryPanelText.FormatRecipe(recipe), Is.EqualTo("2 Iron → 1 Steel · 10 s"));
        }

        [Test]
        public void FormatRecipe_SeveralInputs_JoinsThemWithPlus()
        {
            ResourceDefinition iron = _testObjects.CreateResource("Iron");
            ResourceDefinition coal = _testObjects.CreateResource("Coal");
            ResourceDefinition steel = _testObjects.CreateResource("Steel");
            RecipeDefinition recipe = _testObjects.CreateRecipe(
                "steel",
                new[] { new ResourceAmount(iron, 2), new ResourceAmount(coal, 1) },
                new[] { new ResourceAmount(steel, 1) },
                10f);

            Assert.That(FactoryPanelText.FormatRecipe(recipe), Does.StartWith("2 Iron + 1 Coal →"));
        }

        [Test]
        public void FormatRecipe_FractionOfASecond_ShowsOneDecimal()
        {
            RecipeDefinition recipe = CreateSteelRecipe(durationSeconds: 2.5f);

            Assert.That(FactoryPanelText.FormatRecipe(recipe), Does.EndWith("2.5 s"));
        }

        [Test]
        public void FormatRecipe_WithoutARecipe_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => FactoryPanelText.FormatRecipe(null));
        }

        [TestCase(ProductionSlotStatus.Idle, "Idle")]
        [TestCase(ProductionSlotStatus.Working, "Steel 40%")]
        [TestCase(ProductionSlotStatus.WaitingForSpace, "Steel: storage full")]
        public void FormatSlot_EachStatus_ShowsWhatTheSlotDoes(ProductionSlotStatus status, string expectedText)
        {
            Assert.That(FactoryPanelText.FormatSlot(status, "Steel", 40), Is.EqualTo(expectedText));
        }

        [TestCase(0, 100, 0)]
        [TestCase(40, 100, 40)]
        [TestCase(2, 3, 66)]
        [TestCase(100, 100, 100)]
        public void GetPercentDone_PartOfTheTicksDone_RoundsDown(int ticksDone, int ticksNeeded, int expectedPercent)
        {
            Assert.That(FactoryPanelText.GetPercentDone(ticksDone, ticksNeeded), Is.EqualTo(expectedPercent));
        }

        [Test]
        public void GetPercentDone_IdleSlotWithNoTicksNeeded_IsZero()
        {
            Assert.That(FactoryPanelText.GetPercentDone(ticksDone: 0, ticksNeeded: 0), Is.Zero);
        }

        [Test]
        public void FormatSlot_UnknownStatus_Throws()
        {
            const ProductionSlotStatus UNKNOWN_STATUS = (ProductionSlotStatus)99;

            Assert.Throws<ArgumentOutOfRangeException>(() => FactoryPanelText.FormatSlot(UNKNOWN_STATUS, "Steel", 0));
        }

        [Test]
        public void FormatSlot_WithoutARecipeName_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => FactoryPanelText.FormatSlot(ProductionSlotStatus.Working, recipeName: null, percentDone: 0));
        }

        [Test]
        public void FormatTitle_WithoutABuildingName_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => FactoryPanelText.FormatTitle(buildingName: null, level: 1));
        }

        [Test]
        public void FormatOrder_WithoutARecipeName_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => FactoryPanelText.FormatOrder(recipeName: null, itemsLeftToStart: 1));
        }

        [Test]
        public void FormatOrder_RecipeAndItemsLeft_ShowsBoth()
        {
            Assert.That(FactoryPanelText.FormatOrder("Steel", 3), Is.EqualTo("Steel × 3"));
        }

        [TestCase(true, true, FactoryPanelText.PAUSED_TEXT)]
        [TestCase(true, false, FactoryPanelText.PAUSED_TEXT)]
        [TestCase(false, true, FactoryPanelText.WAITING_FOR_MATERIALS_TEXT)]
        [TestCase(false, false, "")]
        public void FormatWarning_PausedOrWaiting_ShowsNoPowerBeforeMissingMaterials(
            bool isPaused,
            bool isWaitingForMaterials,
            string expectedText)
        {
            Assert.That(FactoryPanelText.FormatWarning(isPaused, isWaitingForMaterials), Is.EqualTo(expectedText));
        }

        private RecipeDefinition CreateSteelRecipe(float durationSeconds)
        {
            ResourceDefinition iron = _testObjects.CreateResource("Iron");
            ResourceDefinition steel = _testObjects.CreateResource("Steel");
            return _testObjects.CreateRecipe(
                "steel",
                new[] { new ResourceAmount(iron, 2) },
                new[] { new ResourceAmount(steel, 1) },
                durationSeconds);
        }
    }
}
