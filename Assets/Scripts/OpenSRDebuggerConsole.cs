using UnityEngine;
using SRDebugger;

public class OpenSRDebuggerConsole : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void DisableCornerTrigger()
    {
        if (!SRDebug.IsInitialized)
            SRDebug.Init();

        SRDebug.Instance.IsTriggerEnabled = false;
    }

    public void OpenConsole()
    {
        if (!SRDebug.IsInitialized)
            SRDebug.Init();

        SRDebug.Instance.IsTriggerEnabled = false;
        SRDebug.Instance.ShowDebugPanel(DefaultTabs.Console, false);
    }
}
