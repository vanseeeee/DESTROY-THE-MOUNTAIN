#if UNITY_EDITOR
using System;
using System.Collections;
using DestroyTheMountain.Mountain;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    internal static class LanChecks
    {
        [MenuItem("Tools/Destroy the Mountain/Test LAN pair (Play Mode)")]
        private static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var host=Create(960);
            host.World.StartCoroutine(Verify(host));
        }

        private static MountainSave Create(float x)
        {
            var root=new GameObject("Temporary LAN world");
            root.transform.position=Vector3.right*x;
            var world=root.AddComponent<DestructibleMountain>();
            var save=root.AddComponent<MountainSave>();
            save.BindTestWorld(world);
            world.SetObserver(root.transform);
            world.Generate();
            return save;
        }

        private static IEnumerator Verify(MountainSave host)
        {
            MountainSave guest=null;
            try
            {
                guest=Create(-960);
                var center=host.transform.position+Vector3.up*72;
                var local=guest.World.Inventory;
                guest.World.Mine(new DigCommand(guest.transform.position+Vector3.up*36,3.2f,4));
                int original=guest.World.RemovedSamples;
                host.World.Mine(new DigCommand(center+Vector3.forward*24,3.2f,4));
                using var server=new LanSession(host,center);
                using var client=new LanSession(guest,center);
                server.Listen(789123,true);
                client.Join("127.0.0.1",789123);
                int stage=0;
                for (int i=0;i<300;i++)
                {
                    float now=Time.unscaledTime;
                    server.Tick(now,center,0,0,0);
                    client.Tick(now,center,0,0,0);
                    if (stage==0 && server.Visible && client.Visible)
                    {
                        if (guest.World.RemovedSamples!=host.World.RemovedSamples)
                            throw new Exception("Invalid snapshot.");
                        client.Request(center+Vector3.up*80,0);
                        client.Request(center,0);
                        stage++;
                    }
                    else if (stage==1 && host.Journal.Count==2 && guest.World.RemovedSamples==host.World.RemovedSamples)
                    {
                        client.Sell();
                        stage++;
                    }
                    else if (stage==2 && guest.World.Inventory.Coins>0)
                    {
                        if (guest.World.Inventory.Coins!=host.World.Inventory.Coins || guest.Journal.Count!=1)
                            throw new Exception("LAN economy or guest journal mismatch.");
                        host.World.Balance.bootsCosts[0]=1;
                        host.World.Balance.crystalTradeCosts[0]=1;
                        if (!host.World.Inventory.Buy(Upgrade.CrystalTrade,host.World.Balance) ||
                            !host.World.Inventory.Buy(Upgrade.Boots,host.World.Balance))
                            throw new Exception("Host failed to buy shared upgrades.");
                        stage++;
                    }
                    else if (stage==3 && guest.World.Inventory.Level(Upgrade.Boots)==1)
                    {
                        if (guest.World.Inventory.SalePrice(Mineral.Crystal,guest.World.Balance)!=132 ||
                            guest.World.Inventory.MovementFactor!=host.World.Inventory.MovementFactor ||
                            guest.World.Inventory.Coins!=host.World.Inventory.Coins)
                            throw new Exception("Shared upgrades did not synchronize.");
                        guest.Leave();
                        if (guest.World.Inventory!=local || guest.World.RemovedSamples!=original)
                            throw new Exception("Guest world was not restored.");
                        Debug.Log("LAN pair OK. Snapshot, poses, mining, sale, boots and guest recovery.");
                        yield break;
                    }
                    yield return null;
                }
                throw new TimeoutException($"LAN test stalled at stage {stage}.");
            }
            finally
            {
                if (guest) UnityEngine.Object.Destroy(guest.gameObject);
                UnityEngine.Object.Destroy(host.gameObject);
            }
        }
    }
}
#endif
