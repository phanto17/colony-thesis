using UnityEngine;

namespace Colony.Tests
{
    /// <summary>
    /// The one place that names the render pipeline's standard shader, which Unity only finds
    /// by its name, and makes test materials with it.
    /// </summary>
    internal static class TestMaterials
    {
        public const string LIT_SHADER_NAME = "Universal Render Pipeline/Lit";

        /// <summary>A material with the standard shader; destroyed with the tracker's other objects.</summary>
        public static Material CreateLit(TestObjectTracker tracker)
        {
            return tracker.Track(new Material(Shader.Find(LIT_SHADER_NAME)));
        }
    }
}
