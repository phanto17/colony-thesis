using System;
using Colony.Data;
using Colony.Tests.Data;
using Colony.UI;
using NUnit.Framework;

namespace Colony.Tests.UI
{
    /// <summary>
    /// Checks the wording of a button on the building picker bar: number key, name and cost.
    /// </summary>
    public sealed class BuildingPickerTextTests
    {
        private const int IRON_COST = 30;
        private const int STEEL_COST = 10;

        private readonly DataTestObjects _testObjects = new DataTestObjects();

        private ResourceDefinition _iron;
        private ResourceDefinition _steel;

        [SetUp]
        public void CreateResources()
        {
            _iron = _testObjects.CreateResource("Iron");
            _steel = _testObjects.CreateResource("Steel");
        }

        [TearDown]
        public void DestroyCreatedObjects()
        {
            _testObjects.DestroyAll();
        }

        [Test]
        public void FormatCost_NoCost_IsFree()
        {
            Assert.That(BuildingPickerText.FormatCost(new ResourceAmount[0]), Is.EqualTo(BuildingPickerText.FREE_COST_TEXT));
        }

        [Test]
        public void FormatCost_OneResource_ShowsAmountAndName()
        {
            ResourceAmount[] buildCostArray = { new ResourceAmount(_iron, IRON_COST) };

            Assert.That(BuildingPickerText.FormatCost(buildCostArray), Is.EqualTo("30 Iron"));
        }

        [Test]
        public void FormatCost_TwoResources_SeparatesThemWithADot()
        {
            ResourceAmount[] buildCostArray =
            {
                new ResourceAmount(_iron, IRON_COST),
                new ResourceAmount(_steel, STEEL_COST),
            };

            Assert.That(BuildingPickerText.FormatCost(buildCostArray), Is.EqualTo("30 Iron \u00b7 10 Steel"));
        }

        [Test]
        public void FormatCost_WithoutAList_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => BuildingPickerText.FormatCost(null));
        }

        [Test]
        public void FormatButton_KeyNameAndCost_PutsTheCostOnASecondLine()
        {
            ResourceAmount[] buildCostArray = { new ResourceAmount(_iron, IRON_COST) };

            string buttonText = BuildingPickerText.FormatButton(keyNumber: 3, "Factory", buildCostArray);

            Assert.That(buttonText, Is.EqualTo("3. Factory\n30 Iron"));
        }

        [Test]
        public void FormatButton_WithoutABuildingName_Throws()
        {
            Assert.Throws<ArgumentNullException>(
                () => BuildingPickerText.FormatButton(keyNumber: 1, buildingName: null, new ResourceAmount[0]));
        }
    }
}
