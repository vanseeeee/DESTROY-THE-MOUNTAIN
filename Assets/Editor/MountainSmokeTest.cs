#if UNITY_EDITOR
using System;
using DestroyTheMountain.Mountain;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Editor
{
    public static class MountainSmokeTest
    {
        [MenuItem("Tools/Destroy the Mountain/Test tunnel (Play Mode)")]
        public static void CheckTunnel()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var root = new GameObject("Temporary mountain test");
            root.transform.position = Vector3.right * 2200;
            try
            {
                var mountain = root.AddComponent<DestructibleMountain>();
                var generation = System.Diagnostics.Stopwatch.StartNew();
                mountain.Generate();
                generation.Stop();
                if (mountain.ModifiedPages != 0 || mountain.InitialSamples <= 0)
                    throw new Exception("Invalid initial field.");
                int chunks = mountain.ActiveChunks;
                var ray = new Ray(root.transform.position + new Vector3(.2f, 1.5f, -460), Vector3.forward);
                if (!HitsRock(root, ray)) throw new Exception("Missing initial collider.");
                var timer = System.Diagnostics.Stopwatch.StartNew();
                for (int z = -450; z <= 450; z += 2)
                    mountain.ApplyDig(new DigCommand(root.transform.position + new Vector3(0, 1.5f, z), 3.2f, 4));
                timer.Stop();
                if (HitsRock(root, ray)) throw new Exception("Tunnel still blocked.");
                if (mountain.RemovedSamples == 0 || mountain.ModifiedPages > 60)
                    throw new Exception("Unexpected volume or edit memory.");
                Debug.Log($"Generated {chunks} chunks in {generation.ElapsedMilliseconds} ms. " +
                    $"Tunnel open after 451 digs in {timer.ElapsedMilliseconds} ms. " +
                    $"{mountain.ModifiedPages} modified pages, {mountain.RemovedSamples} removed samples.");
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
        }

        private static bool HitsRock(GameObject root, Ray ray)
        {
            Physics.SyncTransforms();
            foreach (var collider in root.GetComponentsInChildren<MeshCollider>())
                if (collider.Raycast(ray, out _, 920)) return true;
            return false;
        }
    }
}
#endif
