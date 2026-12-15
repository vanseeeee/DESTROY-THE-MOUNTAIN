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
            host.World.StartCoroutine(Verify(host,2));
        }

        [MenuItem("Tools/Destroy the Mountain/Test four miners (Play Mode)")]
        private static void Four()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var host=Create(960);
            host.World.StartCoroutine(Verify(host,4));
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

        private static IEnumerator Verify(MountainSave host,int size)
        {
            MountainSave guest=null;
            var extra=new MountainSave[size-2];
            var peers=new LanSession[size-2];
            int echoes=0,voices=0;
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
                server.Voice=(speaker,data)=>{ if (speaker==client.LocalId && data[0]==42) voices++; };
                client.Voice=(_,data)=>echoes++;
                int stage=0;
                for (int i=0;i<300;i++)
                {
                    float now=Time.unscaledTime;
                    server.Tick(now,center,0,0,0);
                    client.Tick(now,center,0,0,0);
                    foreach (var other in peers) other?.Tick(now,center,0,0,0);
                    if (stage==0 && server.Players[1].Visible && client.Players[0].Visible)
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
                        // Late arrivals must receive both prior strikes and the upgraded inventory.
                        for (int j=0;j<extra.Length;j++)
                        {
                            extra[j]=Create(-2200-1200*j);
                            peers[j]=new LanSession(extra[j],center);
                            peers[j].Voice=(speaker,data)=>{ if (speaker==client.LocalId && data[0]==42) voices++; };
                            peers[j].Join("127.0.0.1",789123);
                        }
                        stage++;
                    }
                    else if (stage==4 && client.Count==size && server.Count==size &&
                        Array.TrueForAll(peers,p=>p.Count==size))
                    {
                        foreach (var late in extra)
                            if (late.World.RemovedSamples!=host.World.RemovedSamples ||
                                late.World.Inventory.Coins!=host.World.Inventory.Coins ||
                                late.World.Inventory.Level(Upgrade.Boots)!=1)
                                throw new Exception("Late snapshot mismatch.");
                        var packet=new byte[LanSession.VoiceSamples];
                        packet[0]=42;
                        client.Speak(packet);
                        stage++;
                    }
                    else if (stage==5 && voices==size-1)
                    {
                        if (echoes!=0) throw new Exception("Local voice loopback.");
                        guest.Leave();
                        if (guest.World.Inventory!=local || guest.World.RemovedSamples!=original)
                            throw new Exception("Guest world was not restored.");
                        Debug.Log($"LAN {size} OK. Snapshot, poses, mining, sale, upgrades, voice routing and guest recovery.");
                        yield break;
                    }
                    yield return null;
                }
                throw new TimeoutException($"LAN test stalled at stage {stage}.");
            }
            finally
            {
                foreach (var other in peers) other?.Dispose();
                foreach (var late in extra) if (late) UnityEngine.Object.Destroy(late.gameObject);
                if (guest) UnityEngine.Object.Destroy(guest.gameObject);
                UnityEngine.Object.Destroy(host.gameObject);
            }
        }
    }
}
#endif
