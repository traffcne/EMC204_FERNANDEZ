using UnityEngine;

public static class WindowStartupConfig
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureWindow()
    {
#if !UNITY_EDITOR
        int width = Display.main.systemWidth;
        int height = Display.main.systemHeight;
        Screen.SetResolution(width, height, FullScreenMode.MaximizedWindow);
#endif
    }
}