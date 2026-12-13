using System;
using Colony.Game;
using NUnit.Framework;

namespace Colony.Tests.Game
{
    public sealed class BuildingPlaceholderTests
    {
        private const string BOX_NAME = "Test box";

        // Without a material the box would get the render pipeline's default material, which
        // exists only in the Editor, and turn pink in a built game. A missing link must fail
        // at once instead.
        [Test]
        public void Create_NoMaterial_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => BuildingPlaceholder.Create(BOX_NAME, parent: null, material: null));
        }
    }
}
