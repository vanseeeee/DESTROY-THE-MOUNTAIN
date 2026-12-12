using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Editor
{
    internal static class PrototypeCapture
    {
        [InitializeOnLoadMethod]
        private static void Register()
        {
            EditorApplication.update -= CheckKey;
            EditorApplication.update += CheckKey;
        }

        private static bool held;

        private static void CheckKey()
        {
            bool pressed = EditorApplication.isPlaying && Keyboard.current?.f9Key.isPressed == true;
            if (pressed && !held) Capture();
            held = pressed;
        }

        [MenuItem("Tools/Destroy the Mountain/Capture game view (Play Mode)")]
        private static void Capture()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Enter Play Mode first.");
                return;
            }
            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, $"Mountain_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"Queued screenshot for the next rendered frame at {path}");
        }
    }
}
