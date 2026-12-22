using UnityEngine;
using UnityEngine.UIElements;

namespace Colony.UI
{
    /// <summary>
    /// Answers whether the pointer is over a UI element. Every view that must keep a click on
    /// itself from also reaching the world behind it asks here, so the conversion from screen
    /// pixels to panel coordinates is written once.
    /// </summary>
    internal static class PanelPointer
    {
        /// <summary>Allocates nothing; asked every frame.</summary>
        /// <param name="element">May be null or not shown on a panel yet; the answer is then no.</param>
        /// <param name="screenPosition">Pointer position in pixels, origin at the bottom left.</param>
        public static bool IsOver(VisualElement element, Vector2 screenPosition)
        {
            if (element == null || element.panel == null)
            {
                return false;
            }

            // The panel counts pixels from the top of the screen, the Input System from the bottom.
            Vector2 topLeftScreenPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(element.panel, topLeftScreenPosition);
            return element.worldBound.Contains(panelPosition);
        }
    }
}
