#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    internal static class ToolChecks
    {
        [MenuItem("Tools/Destroy the Mountain/Test hand tools")]
        private static void Run()
        {
            foreach (var name in new[] {"HandTools", "HotFlecks", "RockPowder", "OreShards"})
            {
                var shader = Resources.Load<Shader>(name);
                if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new Exception($"Missing or invalid shader {name}.");
            }
            foreach (var name in new[] {"Swing", "Breaker", "Auger", "Clank", "Grind"})
            {
                var clip = Resources.Load<AudioClip>("Tools/" + name);
                if (!clip || clip.samples <= 0) throw new Exception($"Missing sound {name}.");
            }

            var geometry = new ToolGeometry();
            for (int level=0;level<=3;level++) CheckMesh(geometry.Build(HandTool.Pick,false,level));
            foreach (var id in new[] {HandTool.Breaker, HandTool.Auger})
            {
                CheckMesh(geometry.Build(id));
                CheckMesh(geometry.Build(id,true));
            }

            var cycle = new ToolCycle();
            bool Tick(float now, bool held=false, float wheel=0, int slot=-1) =>
                cycle.Tick(now,held,wheel,slot,.27f,1);
            if (Tick(0,true) || Tick(.1f) || !Tick(.15f) || Tick(.24f))
                throw new Exception("Pickaxe must strike once after windup.");
            Tick(.3f,true);
            Tick(.34f,false,-120);
            if (Tick(.49f,true) || cycle.Selected!=HandTool.Breaker || !Tick(.6f,true) || Tick(.62f,true))
                throw new Exception("Unexpected contact during tool change or breaker cooldown.");
            Tick(.8f,false,-1);
            Tick(1.1f);
            if (cycle.Selected!=HandTool.Auger || cycle.Advance<=0)
                throw new Exception("Auger selection failed.");
            Tick(1.2f,false,-1);
            Tick(1.5f);
            if (cycle.Selected!=HandTool.Pick) throw new Exception("Wheel wrap failed.");
            Tick(1.6f,false,1);
            Tick(1.9f);
            if (cycle.Selected!=HandTool.Auger) throw new Exception("Reverse wheel failed.");
            Tick(2,false,0,0);
            Tick(2.3f,true);
            cycle.Cancel();
            if (cycle.Selected!=HandTool.Pick || Tick(2.6f)) throw new Exception("Pending strike after cancel.");
            Debug.Log("Hand tools OK. Meshes, materials, sounds, timing and selection checked.");
        }

        private static void CheckMesh(Mesh mesh)
        {
            try
            {
                var v=mesh.vertices;
                if (v.Length==0 || mesh.colors32.Length!=v.Length || mesh.normals.Length!=v.Length)
                    throw new Exception($"Missing vertex data on {mesh.name}.");
                for (int i=0;i<v.Length;i+=3)
                    if (!(Vector3.Cross(v[i+1]-v[i],v[i+2]-v[i]).sqrMagnitude>0))
                        throw new Exception($"Invalid triangle on {mesh.name}.");
            }
            finally
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
                else UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
    }
}
#endif
