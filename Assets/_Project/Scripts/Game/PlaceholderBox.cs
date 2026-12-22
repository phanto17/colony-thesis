using System;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// A plain box that stands in for a model until the real models arrive: a building, or a
    /// deposit in the ground.
    /// </summary>
    public sealed class PlaceholderBox : MonoBehaviour
    {
        private const float HEIGHT_METRES = 8f;

        // Keeps a visible gap between neighbours, so two buildings do not look like one box.
        private const float SIDE_MARGIN_METRES = 0.5f;
        private const float HALF = 0.5f;
        private const string BASE_COLOR_PROPERTY = "_BaseColor";

        private static readonly int BASE_COLOR_PROPERTY_ID = Shader.PropertyToID(BASE_COLOR_PROPERTY);

        private Renderer _renderer;
        private MaterialPropertyBlock _propertyBlock;

        /// <summary>
        /// Makes a box drawn with the given material. The material must be an asset the scene
        /// refers to: the render pipeline's default material, which a new box would otherwise
        /// get, exists only in the Editor, so in a built game the box would be drawn pink.
        /// </summary>
        public static PlaceholderBox Create(string objectName, Transform parent, Material material)
        {
            if (material == null)
            {
                throw new ArgumentNullException(nameof(material));
            }

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = objectName;
            box.transform.SetParent(parent, worldPositionStays: false);

            // Placement is decided by grid cells, not by physics, so the box needs no collider.
            Destroy(box.GetComponent<Collider>());

            PlaceholderBox placeholderBox = box.AddComponent<PlaceholderBox>();
            placeholderBox._renderer = box.GetComponent<Renderer>();

            // Shared, not copied: every box uses the one material and gets its own colour
            // through the property block in SetColor.
            placeholderBox._renderer.sharedMaterial = material;
            placeholderBox._propertyBlock = new MaterialPropertyBlock();
            return placeholderBox;
        }

        /// <summary>
        /// Stands the box on the footprint, its floor at the height of the footprint centre.
        /// Without a height it is as high as a placeholder building.
        /// </summary>
        public void StandOn(Vector3 footprintCenter, Vector2 footprintSizeMetres, float heightMetres = HEIGHT_METRES)
        {
            float doubleMargin = SIDE_MARGIN_METRES + SIDE_MARGIN_METRES;
            bool isLargeEnough = footprintSizeMetres.x > doubleMargin
                && footprintSizeMetres.y > doubleMargin
                && heightMetres > 0f;
            if (!isLargeEnough)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(footprintSizeMetres),
                    footprintSizeMetres,
                    $"A box needs a height above 0 and a footprint wider than its margins ({doubleMargin} m); " +
                    $"the height is {heightMetres} m.");
            }

            transform.localScale = new Vector3(
                footprintSizeMetres.x - doubleMargin,
                heightMetres,
                footprintSizeMetres.y - doubleMargin);
            transform.position = footprintCenter + (Vector3.up * (heightMetres * HALF));
        }

        public void SetColor(Color color)
        {
            _propertyBlock.SetColor(BASE_COLOR_PROPERTY_ID, color);
            _renderer.SetPropertyBlock(_propertyBlock);
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
