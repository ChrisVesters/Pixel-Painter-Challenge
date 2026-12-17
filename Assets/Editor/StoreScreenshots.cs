using System.IO;
using UnityEditor;
using UnityEngine;

// Saves the Game view as a Google Play phone screenshot into docs/store/screenshots/.
// Menu: Pixel Painter > Take Store Screenshot (Cmd+Shift+K), in Play mode.
// Set the Game view to 1080x1920 (a fixed resolution, added with the + under its
// resolution menu): Google Play wants 9:16, and at least 1080 pixels wide to
// feature the app.
public static class StoreScreenshots
{
    const string FOLDER = "docs/store/screenshots";

    static string pending;
    static double deadline;

    [MenuItem("Pixel Painter/Take Store Screenshot %#k")]
    static void Take()
    {
        if (Screen.width * 16 != Screen.height * 9 || Screen.width < 1080)
            Debug.LogWarning($"The Game view is {Screen.width}x{Screen.height}; "
                + "Google Play wants 9:16 and at least 1080x1920. Set it in the Game view's resolution menu.");

        Directory.CreateDirectory(FOLDER);
        var index = 1;
        string path;
        do path = Path.Combine(FOLDER, $"Phone {index++}.png");
        while (File.Exists(path));

        // Unity writes the file at the end of the frame, with an alpha channel
        // that Google Play does not accept, so it is converted once it exists.
        ScreenCapture.CaptureScreenshot(path);
        pending = path;
        deadline = EditorApplication.timeSinceStartup + 5;
        EditorApplication.update -= WaitForFile;
        EditorApplication.update += WaitForFile;
    }

    [MenuItem("Pixel Painter/Take Store Screenshot %#k", true)]
    static bool CanTake() => EditorApplication.isPlaying;

    static void WaitForFile()
    {
        if (!File.Exists(pending) || new FileInfo(pending).Length == 0)
        {
            if (EditorApplication.timeSinceStartup > deadline)
            {
                EditorApplication.update -= WaitForFile;
                Debug.LogError($"The screenshot {pending} was not written.");
            }
            return;
        }
        EditorApplication.update -= WaitForFile;

        var captured = new Texture2D(2, 2);
        captured.LoadImage(File.ReadAllBytes(pending));
        var opaque = new Texture2D(captured.width, captured.height, TextureFormat.RGB24, false);
        opaque.SetPixels32(captured.GetPixels32());
        File.WriteAllBytes(pending, opaque.EncodeToPNG());
        Debug.Log($"Saved {pending} ({opaque.width}x{opaque.height})");
        Object.DestroyImmediate(captured);
        Object.DestroyImmediate(opaque);
    }
}
