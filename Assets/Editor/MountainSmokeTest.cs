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
            root.transform.position = Vector3.right * 200;
            try
            {
                var mountain = root.AddComponent<DestructibleMountain>();
                mountain.Generate();
                var ray = new Ray(root.transform.position + new Vector3(.2f, 1.5f, -32), Vector3.forward);
                if (!HitsRock(root, ray)) throw new Exception("Missing initial collider.");
                var timer = System.Diagnostics.Stopwatch.StartNew();
                for (int z = -27; z <= 27; z += 2)
                    mountain.ApplyDig(new DigCommand(root.transform.position + new Vector3(0, 1.5f, z), 2.5f, 4));
                timer.Stop();
                if (HitsRock(root, ray)) throw new Exception("Tunnel still blocked.");
                Debug.Log($"Tunnel open. 28 synchronous digs took {timer.ElapsedMilliseconds} ms.");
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
                if (collider.Raycast(ray, out _, 64)) return true;
            return false;
        }
    }
}
#endif
