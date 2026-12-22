using System.Collections.Generic;
using UnityEngine;

namespace Colony.Tests
{
    /// <summary>
    /// Remembers the Unity objects one test creates and destroys them all afterwards. Unity
    /// objects (data definitions, materials, game objects) are not cleaned up when a test ends,
    /// so without this they would pile up in the Editor from test to test.
    /// </summary>
    internal sealed class TestObjectTracker
    {
        private readonly List<Object> _trackedObjectList = new List<Object>();

        /// <summary>Remembers the object and hands it back, so creation stays one expression.</summary>
        public T Track<T>(T createdObject) where T : Object
        {
            _trackedObjectList.Add(createdObject);
            return createdObject;
        }

        public void DestroyAll()
        {
            for (int i = 0; i < _trackedObjectList.Count; i++)
            {
                Object.DestroyImmediate(_trackedObjectList[i]);
            }

            _trackedObjectList.Clear();
        }
    }
}
