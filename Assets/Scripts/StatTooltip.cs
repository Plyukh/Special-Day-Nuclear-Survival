using UnityEngine;
using UnityEngine.EventSystems;

public class StatTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    DragAndDrop dragAndDrop;
    int statIndex;

    public void Bind(DragAndDrop owner, int index)
    {
        dragAndDrop = owner;
        statIndex = index;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (dragAndDrop != null)
            dragAndDrop.ShowStat(statIndex, (RectTransform)transform);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (dragAndDrop != null)
            dragAndDrop.HideStat(statIndex);
    }
}
