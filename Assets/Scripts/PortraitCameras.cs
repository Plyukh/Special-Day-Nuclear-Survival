using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// В каждой сцене портреты NPC, игрока и инвентаря — отдельные камеры в RenderTexture.
/// На экран мир рисует только Main Camera. Портретные камеры выключены, пока их окно закрыто.
/// </summary>
public static class PortraitCameras
{
    const string NpcTextureName = "NPC Render Texture";
    const string PlayerTextureName = "Player Render Texture";
    const string InventoryTextureName = "Inventory Player";

    static Camera npc;
    static Camera playerPortrait;
    static Camera inventory;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        npc = null;
        playerPortrait = null;
        inventory = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        npc = null;
        playerPortrait = null;
        inventory = null;

        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < cameras.Length; i++)
        {
            Camera cam = cameras[i];
            if (cam == null || cam.targetTexture == null || cam.CompareTag("MainCamera"))
                continue;

            string textureName = cam.targetTexture.name;
            if (textureName == NpcTextureName)
                npc = cam;
            else if (textureName == PlayerTextureName)
                playerPortrait = cam;
            else if (textureName == InventoryTextureName)
                inventory = cam;
            else
                continue;

            StopRendering(cam);
        }
    }

    public static void BeginDialogue(Transform anchor)
    {
        if (npc != null && anchor != null)
        {
            npc.transform.SetParent(anchor);
            npc.transform.localPosition = Vector3.zero;
            npc.transform.localRotation = Quaternion.identity;
        }

        StartRendering(npc);
        StartRendering(playerPortrait);
    }

    public static void EndDialogue()
    {
        StopRendering(npc);
        StopRendering(playerPortrait);
    }

    public static void SetInventory(bool rendering)
    {
        if (rendering)
            StartRendering(inventory);
        else
            StopRendering(inventory);
    }

    static void StartRendering(Camera cam)
    {
        if (cam == null)
            return;

        MakeCheap(cam);
        cam.enabled = true;
    }

    static void StopRendering(Camera cam)
    {
        if (cam == null)
            return;

        MakeCheap(cam);
        cam.enabled = false;
    }

    static void MakeCheap(Camera cam)
    {
        cam.allowHDR = false;
        cam.allowMSAA = false;

        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderShadows = false;
        data.renderPostProcessing = false;
        data.antialiasing = AntialiasingMode.None;
        data.requiresColorOption = CameraOverrideOption.Off;
        data.requiresDepthOption = CameraOverrideOption.Off;
    }
}
