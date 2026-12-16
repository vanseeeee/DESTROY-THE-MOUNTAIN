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
                server.Outfit=3;
                client.Outfit=5;
                server.Listen(789123,true);
                client.Join("127.0.0.1",789123);
                server.Voice=(speaker,data)=>{ if (speaker==client.LocalId && data[0]==42) voices++; };
                client.Voice=(_,data)=>echoes++;
                int stage=0;
                var garage=new Vector3(-10,0,-440);
                Vector3 guestFeet=center;
                for (int i=0;i<600;i++)
                {
                    float now=Time.unscaledTime;
                    server.Tick(now,center,0,0,0);
                    client.Tick(now,guestFeet,0,0,0);
                    foreach (var other in peers) other?.Tick(now,center,0,0,0);
                    if (stage==0 && server.Players[1].Visible && client.Players[0].Visible)
                    {
                        if (server.Players[1].Outfit!=5 || client.Players[0].Outfit!=3)
                            throw new Exception("Outfit mismatch.");
                        if (guest.World.RemovedSamples!=host.World.RemovedSamples)
                            throw new Exception("Invalid snapshot.");
                        client.Request(center+Vector3.up*80,0);
                        client.Request(center,0);
                        stage++;
                    }
                    else if (stage==1 && host.Journal.Count==2 && guest.World.RemovedSamples==host.World.RemovedSamples)
                    {
                        if (host.World.Inventory.Hits(1)!=1 || host.World.Inventory.Units(1)<=0)
                            throw new Exception("Missing guest contribution.");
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
                            if (late.World.Inventory.Units(1)!=host.World.Inventory.Units(1))
                                throw new Exception("Late contribution mismatch.");
                        foreach (var peer in peers)
                            if (peer.Players[1].Outfit!=5) throw new Exception("Late outfit mismatch.");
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
                        var bag=host.World.Inventory;
                        var rules=host.World.Balance;
                        bag.Collect(new[]{0,0,0,0,0,0,1000000});
                        bag.Sell(rules);
                        for (int j=0;j<3;j++) bag.Buy(Upgrade.Pack,rules);
                        for (int j=0;j<=4;j++)
                        {
                            for (int k=0;k<5;k++) bag.Buy(Upgrade.Head,rules);
                            if (j<4) bag.BuyTool(j+1,rules);
                        }
                        if (!bag.BuyVehicle(0,rules) || !bag.BuyVehicle(1,rules))
                            throw new Exception("Test equipment locked.");
                        guestFeet=garage;
                        stage++;
                    }
                    else if (stage==6 && guest.World.Inventory.CrawlerReady &&
                        Vector3.Distance(server.Players[client.LocalId].Position,garage)<1)
                    {
                        client.Seat(true);
                        stage++;
                    }
                    else if (stage==7 && client.SeatGranted)
                    {
                        client.SeatGranted=false;
                        server.Seat(true);
                        if (server.Driver!=client.LocalId) throw new Exception("Driver was displaced.");
                        guest.World.Inventory.Park(garage,45);
                        stage++;
                    }
                    else if (stage==8 && host.World.Inventory.ParkingYaw==45)
                    {
                        client.Seat(false);
                        client.Launch(garage+Vector3.forward*18,Vector3.forward);
                        stage++;
                    }
                    else if (stage==9 && client.Driver<0 && guest.World.Inventory.Bore(0).Remaining>0)
                    {
                        guestFeet=center;
                        client.Flying=true;
                        stage++;
                    }
                    else if (stage==10 && server.Players[client.LocalId].Flying &&
                        Vector3.Distance(server.Players[client.LocalId].Position,center)<1)
                    {
                        client.Pulse(3,center+Vector3.up*20,Vector3.up);
                        stage++;
                    }
                    else if (stage==11 && host.Journal.Count==3 &&
                        guest.World.RemovedSamples==host.World.RemovedSamples)
                    {
                        guest.Leave();
                        if (guest.World.Inventory!=local || guest.World.RemovedSamples!=original)
                            throw new Exception("Guest world was not restored.");
                        Debug.Log($"LAN {size} OK. Snapshot, poses, mining, sale, upgrades, shared seat, automatic drill, sky lift, voice routing and guest recovery.");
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
