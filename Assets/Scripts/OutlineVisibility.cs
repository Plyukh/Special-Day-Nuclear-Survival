using UnityEngine;
using UnityEngine.SceneManagement;

// QuickOutline draws extra passes while the component is enabled, even at width 0.
// Keep it disabled until someone asks for a visible width. Do not edit the vendor script.
public static class OutlineVisibility
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Outline[] outlines = Object.FindObjectsByType<Outline>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < outlines.Length; i++)
        {
            Outline outline = outlines[i];
            if (outline != null && outline.enabled && outline.OutlineWidth <= 0f)
                outline.enabled = false;
        }
    }

    public static void Show(Outline outline, float width)
    {
        if (outline == null)
            return;

        if (!outline.enabled)
            outline.enabled = true;
        if (!Mathf.Approximately(outline.OutlineWidth, width))
            outline.OutlineWidth = width;
    }

    public static void Hide(Outline outline)
    {
        if (outline == null)
            return;

        if (outline.OutlineWidth != 0f)
            outline.OutlineWidth = 0f;
        if (outline.enabled)
            outline.enabled = false;
    }
}
