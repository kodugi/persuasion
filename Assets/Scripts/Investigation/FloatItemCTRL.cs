using UnityEngine;
using UnityEngine.UI;

namespace Investigation
{
    public class FloatItemCTRL : MonoBehaviour
    {
        private InventoryManager inventoryManager;
        private RectTransform canvasRect;
        private RectTransform floatingItemRect;
        private Camera canvasCamera;

        public void Initialize(InventoryManager owner, Canvas canvas)
        {
            inventoryManager = owner;
            if (canvas == null)
            {
                Debug.LogError("FloatItemCTRL requires a Canvas reference.", this);
                return;
            }

            canvasRect = canvas.transform as RectTransform;
            floatingItemRect = transform as RectTransform;
            canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private void Update()
        {
            if (canvasRect == null || floatingItemRect == null || inventoryManager == null)
            {
                Destroy(gameObject);
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                Input.mousePosition,
                canvasCamera,
                out Vector2 localPoint);

            floatingItemRect.anchoredPosition = localPoint;

            if (!Input.GetMouseButtonUp(0))
            {
                return;
            }
            inventoryManager.ItemRelease();
            Destroy(gameObject);
        }
    }
}
