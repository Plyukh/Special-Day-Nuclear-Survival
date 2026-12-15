using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Единая точка для мыши (Editor/ПК), Device Simulator и первого пальца на Android/iOS.
/// </summary>
public static class PrimaryPointerInput
{
    static readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(16);
    static PointerEventData cachedPointerEventData;
    static EventSystem cachedEventSystem;

    public static bool GetPrimaryDownThisFrame(out Vector2 screenPosition)
    {
        screenPosition = Input.mousePosition;

        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            screenPosition = t.position;
            if (t.phase == TouchPhase.Began)
                return true;
        }

        if (Input.GetMouseButtonDown(0))
        {
            screenPosition = Input.mousePosition;
            return true;
        }

        return false;
    }

    public static bool GetPrimaryUpThisFrame(out Vector2 screenPosition)
    {
        screenPosition = Input.mousePosition;

        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            screenPosition = t.position;
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                return true;
        }

        if (Input.GetMouseButtonUp(0))
        {
            screenPosition = Input.mousePosition;
            return true;
        }

        return false;
    }

    public static Vector2 GetPrimaryScreenPosition()
    {
        if (Input.touchCount > 0)
            return Input.GetTouch(0).position;
        return Input.mousePosition;
    }

    /// <summary>
    /// Проверяет, находится ли указанная экранная точка (или текущий указатель EventSystem) над UI.
    /// Работает одинаково для мыши, Device Simulator и тача на Android/iOS.
    /// </summary>
    public static bool IsPointerOverUI(Vector2 screenPosition)
    {
        EventSystem es = EventSystem.current;
        if (es == null)
            return false;

        if (cachedEventSystem != es || cachedPointerEventData == null)
        {
            cachedEventSystem = es;
            cachedPointerEventData = new PointerEventData(es);
        }

        cachedPointerEventData.Reset();
        cachedPointerEventData.position = screenPosition;
        uiRaycastResults.Clear();
        es.RaycastAll(cachedPointerEventData, uiRaycastResults);
        if (uiRaycastResults.Count > 0)
            return true;

        if (Input.touchCount > 0)
        {
            if (es.IsPointerOverGameObject(Input.GetTouch(0).fingerId))
                return true;
        }
        else if (es.IsPointerOverGameObject())
        {
            return true;
        }

        return false;
    }
}