using System;
using Colony.Game;
using NUnit.Framework;

namespace Colony.Tests.Game
{
    /// <summary>
    /// Checks that a placeholder box cannot be made without its material. Standing a box on a
    /// footprint needs a running scene and is checked by hand (knowledge base document 05).
    /// </summary>
    public sealed class PlaceholderBoxTests
    {
        private const string BOX_NAME = "Test box";

        // Without a material the box would get the render pipeline's default material, which
        // exists only in the Editor, and turn pink in a built game. A missing link must fail
        // at once instead.
        [Test]
        public void Create_NoMaterial_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => PlaceholderBox.Create(BOX_NAME, parent: null, material: null));
        }
    }
}
