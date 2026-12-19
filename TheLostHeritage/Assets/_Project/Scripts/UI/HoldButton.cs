using UnityEngine;
using UnityEngine.EventSystems;

namespace LostHeritage
{
    /// <summary>Hold-to-walk arrow on the HUD. Direction: -1 = left, 1 = right.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public int Direction = 1;

        public void OnPointerDown(PointerEventData eventData)
        {
            Player.Hold = Direction;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Release();
        }

        void OnDisable()
        {
            Release();
        }

        void Release()
        {
            if (Player.Hold == Direction) Player.Hold = 0;
        }
    }
}
