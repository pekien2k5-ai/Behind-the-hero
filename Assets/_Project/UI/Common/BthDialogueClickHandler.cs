using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BTH.UI
{
    /// <summary>Bắt sự kiện nhấp chuột trái mà không chặn thao tác cuộn con lăn hoặc kéo ScrollRect.</summary>
    public sealed class BthDialogueClickHandler : MonoBehaviour, IPointerClickHandler
    {
        public event Action Clicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
            {
                Clicked?.Invoke();
            }
        }
    }
}
