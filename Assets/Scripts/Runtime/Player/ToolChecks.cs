#if UNITY_EDITOR
using System;
using System.IO;
using DestroyTheMountain.Mountain;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    internal static class ToolChecks
    {
        [MenuItem("Tools/Destroy the Mountain/Test hand tools")]
        private static void Run()
        {
            foreach (var name in new[] {"HandTools", "HotFlecks", "RockPowder", "OreShards", "ExcavationBeam"})
            {
                var shader = Resources.Load<Shader>(name);
                if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new Exception($"Missing or invalid shader {name}.");
            }
            TrackLoop.Sample(-.25f,out float y,out float z,out float angle);
            TrackLoop.Sample(TrackLoop.Length-.25f,out float y2,out float z2,out float angle2);
            if (Mathf.Abs(y-y2)+Mathf.Abs(z-z2)+Mathf.Abs(angle-angle2)>.0001f)
                throw new Exception("Track loop discontinuity in reverse.");
            if (IndustrialTools.Available(99,100000)!=0 || IndustrialTools.Available(100,100000)!=1 ||
                IndustrialTools.Available(999,100000)!=1 || IndustrialTools.Available(1000,100000)!=2)
                throw new Exception("Unexpected crawler module unlock threshold.");
            foreach (var name in new[] {"Swing", "Breaker", "Auger", "Clank", "Grind", "Fracture"})
            {
                var clip = Resources.Load<AudioClip>("Tools/" + name);
                if (!clip || clip.samples <= 0) throw new Exception($"Missing sound {name}.");
            }

            CheckPurchases();
            CheckAutoSale();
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
            if (cycle.Selected!=HandTool.Auger || cycle.Advance<=0 || cycle.Radius<=1.16f)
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

        private static void CheckPurchases()
        {
            var rules = new MiningBalance { breakerCost = 30, augerCost = 70 };
            var bag = new MiningState();
            bag.CycleTool(-1);
            if (bag.SelectedSlot != 0 || bag.SelectTool(1) || bag.BuyTool(1,rules))
                throw new Exception("New inventory must start with the pick alone.");
            bag.Collect(new[] {100,0,0,0,0,0,0});
            bag.Sell(rules);
            if (bag.BuyTool(2,rules) || !bag.BuyTool(1,rules) || bag.BuyTool(1,rules) ||
                bag.Coins != 70 || bag.SelectedSlot != 1)
                throw new Exception("Incorrect tool order or duplicate debit.");
            bag.CycleTool(-1);
            if (bag.SelectedSlot != 0 || !bag.BuyTool(2,rules) || bag.Coins != 0)
                throw new Exception("Locked slot or exact-price purchase failed.");

            string path = Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".dtm");
            try
            {
                if (bag.CrawlerReady) throw new Exception("Crawler unlocked without automatic sales.");
                bag.Collect(new[] {10000,0,0,0,0,0,0});
                bag.Sell(rules);
                for (int i=0;i<3;i++) bag.Buy(Upgrade.Pack,rules);
                if (!bag.CrawlerReady) throw new Exception("Crawler stayed locked.");
                bag.Park(new Vector3(-10,1,-412),83);
                DigJournal.Write(path,42,Array.Empty<DigCommand>(),bag);
                DigJournal.Read(path,42,out var copy);
                if (copy.SelectedSlot != 2 || copy.OwnedTools != 3 || copy.Coins != bag.Coins ||
                    !copy.Parked || copy.ParkingYaw != 83 || copy.ParkingPoint != bag.ParkingPoint)
                    throw new Exception("Tool inventory did not survive reload.");

                // Strip the appended fields and recompute each earlier payload digest.
                byte[] current = File.ReadAllBytes(path);
                using var sha = System.Security.Cryptography.SHA256.Create();
                for (int version = 3; version >= 1; version--)
                {
                    current[3] = (byte)('0'+version);
                    int length = 12 + (version == 3 ? MiningState.ToolBytes : version == 2 ? MiningState.PreviousBytes : 0);
                    using (var file = File.Create(path))
                    {
                        file.Write(current,0,length);
                        file.Write(sha.ComputeHash(current,0,length),0,32);
                    }
                    DigJournal.Read(path,42,out var migrated);
                    if (migrated.OwnedTools != 3 || migrated.SelectedSlot != (version == 3 ? 2 : 0) || migrated.Parked)
                        throw new Exception($"DTM{version} migration removed tools.");
                }
            }
            finally
            {
                File.Delete(path);
                File.Delete(path+".tmp");
            }
        }

        private static void CheckAutoSale()
        {
            var rules = new MiningBalance { initialCapacity = 100, packCosts = new[] {1,1,1} };
            var bag = new MiningState();
            bag.Collect(new[] {3,0,0,0,0,0,0});
            bag.Sell(rules);
            for (int i = 0; i < 3; i++)
            {
                if (bag.AutoSell || bag.CanCollect(bag.Capacity(rules)+1,rules) || !bag.Buy(Upgrade.Pack,rules))
                    throw new Exception("Premature automatic sale.");
            }
            if (!bag.AutoSell || !bag.CanCollect(801,rules)) throw new Exception("Delivery unavailable.");
            foreach (int gold in new[] {1,4})
            {
                int revision = bag.Revision;
                long before = bag.Coins;
                long partial = bag.Deposit(new[] {0,799,0,0,0,0,0},799,rules);
                if (partial != 0 || bag.Load != 799 || bag.Coins != before)
                    throw new Exception("Sold a partial pack.");
                long paid = bag.Deposit(new[] {0,0,0,0,gold,0,0},gold,rules);
                if (paid != 799*rules.stone + gold*rules.gold || bag.Coins != before + paid ||
                    bag.Load != 0 || bag.Sell(rules) != 0 || bag.Revision != revision+2)
                    throw new Exception("Incorrect shipment or duplicate payout.");
            }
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
