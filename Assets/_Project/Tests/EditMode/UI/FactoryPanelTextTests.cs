using System;
using Colony.Data;
using Colony.Economy;
using Colony.Tests.Data;
using Colony.UI;
using NUnit.Framework;

namespace Colony.Tests.UI
{
    public sealed class FactoryPanelTextTests
    {
        private readonly DataTestObjects _objects = new DataTestObjects();

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _objects.DestroyAll();
        }

        [Test]
        public void FormatTitle_ShowsNameAndLevel()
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
            ResourceDefinition iron = _objects.CreateResource("Iron");
            ResourceDefinition coal = _objects.CreateResource("Coal");
            ResourceDefinition steel = _objects.CreateResource("Steel");
            RecipeDefinition recipe = _objects.CreateRecipe(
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
        [TestCase(0, 0, 0)]
        public void GetPercentDone_RoundsDown(int ticksDone, int ticksNeeded, int expectedPercent)
        {
            Assert.That(FactoryPanelText.GetPercentDone(ticksDone, ticksNeeded), Is.EqualTo(expectedPercent));
        }

        [Test]
        public void FormatOrder_ShowsRecipeAndItemsLeft()
        {
            Assert.That(FactoryPanelText.FormatOrder("Steel", 3), Is.EqualTo("Steel × 3"));
        }

        [TestCase(true, true, FactoryPanelText.PAUSED_TEXT)]
        [TestCase(true, false, FactoryPanelText.PAUSED_TEXT)]
        [TestCase(false, true, FactoryPanelText.WAITING_FOR_MATERIALS_TEXT)]
        [TestCase(false, false, "")]
        public void FormatWarning_NoPowerComesBeforeMissingMaterials(
            bool isPaused,
            bool isWaitingForMaterials,
            string expectedText)
        {
            Assert.That(FactoryPanelText.FormatWarning(isPaused, isWaitingForMaterials), Is.EqualTo(expectedText));
        }

        private RecipeDefinition CreateSteelRecipe(float durationSeconds)
        {
            ResourceDefinition iron = _objects.CreateResource("Iron");
            ResourceDefinition steel = _objects.CreateResource("Steel");
            return _objects.CreateRecipe(
                "steel",
                new[] { new ResourceAmount(iron, 2) },
                new[] { new ResourceAmount(steel, 1) },
                durationSeconds);
        }
    }
}
