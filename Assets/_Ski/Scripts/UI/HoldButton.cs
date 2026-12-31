using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlpineSki
{
    /// <summary>Basılı tutulduğu sürece Held = true olan dokunmatik düğme.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);
        void OnDisable() => Set(false);

        void Set(bool held)
        {
            Held = held;
            var image = GetComponent<Image>();
            if (image != null) image.color = new Color(0.08f, 0.2f, 0.35f, held ? 0.85f : 0.45f);
        }
    }
}
