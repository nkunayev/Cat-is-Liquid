using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ensures the menu scene is shown before gameplay starts.
/// </summary>
public static class LaunchFlowGuard
{
    private static bool startedFromMenu;
    private static bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if (hooked)
        {
            return;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        hooked = true;
    }

    public static void MarkStartedFromMenu()
    {
        startedFromMenu = true;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Build index convention in this project:
        // 0 = Menu, 1 = Gameplay.
        if (scene.buildIndex != 1)
        {
            return;
        }

        if (startedFromMenu)
        {
            EnsureEscapeCreditsManager();
            return;
        }

        SceneManager.LoadScene(0);
    }

    static void EnsureEscapeCreditsManager()
    {
        EscapeCreditsRuntimeManager existing = Object.FindFirstObjectByType<EscapeCreditsRuntimeManager>();
        if (existing != null)
        {
            return;
        }

        GameObject go = new GameObject("EscapeCreditsRuntimeManager");
        go.AddComponent<EscapeCreditsRuntimeManager>();
    }
}
