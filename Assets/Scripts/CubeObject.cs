using UnityEngine;
using System.Collections;

public class CubeObject : Interactable
{
    public Door door;
    private bool click;

    private Renderer targetRenderer;
    private Room cachedRoom;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
    }

    protected new void OnEnable()
    {
        base.OnEnable();
        cachedRoom = GetComponentInParent<Room>();
    }

    public void ClickMesh()
    {
        if (outlineSuppressed || outline == null)
            return;

        if (!outline.enabled)
            outline.enabled = true;
        outline.OutlineWidth = 3;
        click = true;
    }

    public new void Update()
    {
        // ClickMesh sets width 3 for this click. The old Update put the room
        // width back first, so the swell to 10 never actually ran. Clear the
        // click and let the room rule settle on the next pass, once.
        if (click)
            click = false;

        base.Update();

        if (cachedRoom == null)
            cachedRoom = GetComponentInParent<Room>();

        if (cachedRoom != null && cachedRoom.find && fadeRoutine == null && targetRenderer != null && gameObject.activeInHierarchy)
            fadeRoutine = StartCoroutine(FadeOutAndDisable());
    }

    private IEnumerator FadeOutAndDisable()
    {
        const float alphaStep = 2f / 255f;

        while (targetRenderer != null && targetRenderer.material.color.a > alphaStep)
        {
            var c = targetRenderer.material.color;
            c.a = Mathf.Max(0f, c.a - alphaStep);
            targetRenderer.material.color = c;
            yield return null;
        }

        if (targetRenderer != null)
        {
            var c = targetRenderer.material.color;
            c.a = 0f;
            targetRenderer.material.color = c;
        }

        gameObject.SetActive(false);
        fadeRoutine = null;
    }
}
