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

            foreach (var name in new[] {"Meadow","Dusk","Hollow","Geode","Ridgeline","Crawler"})
            {
                var clip=Resources.Load<AudioClip>("Audio/"+name);
                if (!clip || clip.length<5) throw new Exception($"Missing or truncated audio loop {name}.");
            }
            if (RockField.GeodeResonance(new Vector3(83,10,-212))<.99f ||
                RockField.GeodeResonance(Vector3.zero)>0)
                throw new Exception("Invalid geode sound range.");
            CheckPurchases();
            CheckAutoSale();
            var geometry = new ToolGeometry();
            CheckMesh(geometry.Skiff());
            foreach (ToolGeometry.DeliveryPart part in Enum.GetValues(typeof(ToolGeometry.DeliveryPart)))
                CheckMesh(geometry.Delivery(part));
            for (int i=0;i<6;i++) CheckMesh(geometry.Miner(i));
            for (int level=0;level<=5;level++) CheckMesh(geometry.Build(HandTool.Pick,false,level));
            foreach (var id in new[] {HandTool.Breaker, HandTool.Auger, HandTool.Corer, HandTool.Plasma, HandTool.Resonator})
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
            Tick(1.2f,false,0,5);
            Tick(1.5f);
            Tick(1.51f,false,-1);
            Tick(1.8f);
            if (cycle.Selected!=HandTool.Pick) throw new Exception("Wheel wrap failed.");
            Tick(1.81f,false,1);
            Tick(2.1f);
            if (cycle.Selected!=HandTool.Resonator) throw new Exception("Reverse wheel failed.");
            Tick(2.2f,false,0,0);
            Tick(2.5f,true);
            cycle.Cancel();
            if (cycle.Selected!=HandTool.Pick || Tick(2.8f)) throw new Exception("Pending strike after cancel.");
            Debug.Log("Hand tools OK. Meshes, materials, sounds, timing and selection checked.");
        }

        private static void CheckPurchases()
        {
            var rules=new MiningBalance();
            var progress=new MiningState();
            progress.RecordStrike(0,10,101,rules);
            if (progress.Coins!=0) throw new Exception("Premature 10% payout.");
            progress.RecordStrike(10,31,101,rules);
            long expectedBonus=rules.Reward(1)+rules.Reward(2)+rules.Reward(3);
            if (progress.Coins!=expectedBonus || progress.Bonuses!=expectedBonus)
                throw new Exception("Skipped a reward on a large strike.");
            progress.Second();
            progress.Collect(new[]{0,5,0,0,0,0,0});
            long sold=progress.Sell(rules);
            foreach (var skill in new[]{Upgrade.Reach,Upgrade.Jump})
            {
                for (int i=0;i<5;i++) if (!progress.Buy(skill,rules)) throw new Exception("Skill locked.");
                if (progress.Buy(skill,rules)) throw new Exception("Skill cap ignored.");
            }
            var snapshot=DigJournal.Encode(42,Array.Empty<DigCommand>(),progress);
            DigJournal.Decode(snapshot,42,out var loaded);
            loaded.RecordStrike(31,32,101,rules);
            if (loaded.ReachBonus!=3.75f || loaded.JumpFactor!=1.75f || loaded.PlayedSeconds!=1 ||
                loaded.Sales!=sold || loaded.Shipments!=1 || loaded.Bonuses!=expectedBonus || loaded.ProductiveHits!=3)
                throw new Exception("Campaign stats lost or duplicated.");
            loaded.RecordStrike(32,90,101,rules,2);
            loaded.RecordStrike(90,101,101,rules,MiningState.Bores);
            var completed=DigJournal.Encode(42,Array.Empty<DigCommand>(),loaded);
            DigJournal.Decode(completed,42,out var team);
            if (team.Units(0)!=32 || team.Hits(0)!=3 || team.Units(2)!=58 ||
                team.Units(MiningState.Bores)!=11 || team.ProductiveHits!=5)
                throw new Exception("Finish contributions did not survive reload.");
            team.NewGuest(2);
            if (team.Units(2)!=0 || team.ProductiveHits!=5)
                throw new Exception("Replacement inherited a previous guest's work.");
            for (int i=4;i<=10;i++) expectedBonus+=rules.Reward(i);
            if (loaded.Bonuses!=expectedBonus) throw new Exception("Missing completion bonus.");
            var bag=new MiningState();
            if (bag.Buy(Upgrade.CrystalTrade,rules) || bag.Buy(Upgrade.Boots,rules) || bag.Buy(Upgrade.Head,rules) || bag.SelectTool(1) || bag.BuyTool(1,rules))
                throw new Exception("New inventory must start with the pick alone.");
            bag.Collect(new[]{0,0,0,0,0,0,2000000});
            bag.Sell(rules);
            bag.Collect(new[]{0,0,0,0,0,2,3});
            for (int level=1;level<=MiningState.TradeLimit;level++)
            {
                long before=bag.Coins;
                if (!bag.Buy(Upgrade.CrystalTrade,rules) || before-bag.Coins!=rules.crystalTradeCosts[level-1] ||
                    bag.Value(rules)!=2*55+3*(110+22*level))
                    throw new Exception("Crystal sale multiplier or upgrade cost mismatch.");
            }
            if (bag.Buy(Upgrade.CrystalTrade,rules) || bag.Sell(rules)!=770)
                throw new Exception("Invalid maximum crystal price.");
            for (int level=0;level<MiningState.BootsLimit;level++)
            {
                long coins=bag.Coins;
                if (!bag.Buy(Upgrade.Boots,rules) || coins-bag.Coins!=rules.bootsCosts[level])
                    throw new Exception("Invalid boots purchase.");
            }
            if (bag.MovementFactor!=1.5f || bag.Buy(Upgrade.Boots,rules) || bag.SpeedFactor!=1f)
                throw new Exception("Boots limit or strike rate changed.");
            for (int i=0;i<3;i++) bag.Buy(Upgrade.Pack,rules);
            bag.Collect(new[]{0,0,0,0,0,0,1});
            int stones=bag.Capacity(rules)-3;
            if (bag.Deposit(new[]{0,stones,0,0,0,0,2},stones+2,rules)!=stones*rules.stone+660 || bag.Load!=0)
                throw new Exception("Crystal auto-sale mismatch.");
            if (bag.BuyVehicle(0,rules) || bag.BuyVehicle(1,rules) || bag.BuyVehicle(2,rules))
                throw new Exception("Premature vehicle purchase.");
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".dtm");
            try
            {
                for (int i=0;i<MiningState.ToolCount;i++)
                {
                    if (bag.SelectedSlot!=i || bag.Rank(i)!=0) throw new Exception("Upgrades leaked to next tool.");
                    for (int j=0;j<4;j++) bag.Buy(j%2==0 ? Upgrade.Head : Upgrade.Speed,rules);
                    long before=bag.Coins;
                    if (bag.BuyTool(i+1,rules) || bag.Coins!=before) throw new Exception("Level 4 bypass.");
                    bag.Buy(Upgrade.Head,rules);
                    if (i==2)
                    {
                        // At this point the prefix is also valid as an old max-pack save.
                        bag.Park(new Vector3(-10,1,-412),83);
                        CheckLegacy(path,bag);
                    }
                    if (i==3 && !bag.BuyVehicle(0,rules)) throw new Exception("Crawler stayed locked.");
                    if (i==4 && !bag.BuyVehicle(1,rules)) throw new Exception("Skiff stayed locked.");
                    if (i+1==MiningState.ToolCount) break;
                    before=bag.Coins;
                    if (!bag.BuyTool(i+1,rules) || bag.BuyTool(i+1,rules) || bag.Coins!=before-rules.ToolCost(i+1))
                        throw new Exception("Tool unlock or duplicate debit.");
                }
                for(int i=0;i<3;i++) if (!bag.BuyVehicle(2,rules)) throw new Exception("Lift upgrade failed.");
                if (bag.BuyVehicle(2,rules) || bag.BuyVehicle(0,rules) || bag.BuyVehicle(1,rules))
                    throw new Exception("Repeated vehicle purchase.");
                if (bag.Tune(Machine.Laser,0,rules) || bag.Tune(Machine.Array,1,rules))
                    throw new Exception("Bypassed module threshold.");
                foreach (Machine part in Enum.GetValues(typeof(Machine)))
                {
                    for (int level=0;level<MiningState.MachineLimit;level++)
                    {
                        long expected=bag.Coins-bag.TunePrice(part,rules);
                        if (!bag.Tune(part,2,rules) || bag.Coins!=expected || bag.MachineLevel(part)!=level+1)
                            throw new Exception("Module debit or level mismatch.");
                    }
                    if (bag.Tune(part,2,rules)) throw new Exception("Module cap exceeded.");
                }
                if (!bag.LaunchBore(0,new Vector3(20,300,80),Vector3.down) ||
                    !bag.LaunchBore(1,new Vector3(20,30,80),Vector3.forward) ||
                    bag.LaunchBore(0,Vector3.zero,Vector3.up)) throw new Exception("Bore launch failed.");
                bag.StepBore(0,true);
                bag.StepBore(1,false);
                bag.StepBore(1,false);
                for(int i=0;i<2;i++) bag.Buy(Upgrade.Head,rules);
                for(int i=0;i<3;i++) bag.Buy(Upgrade.Speed,rules);
                if (bag.Rank(5)!=10 || bag.Buy(Upgrade.Head,rules) || bag.Buy(Upgrade.Speed,rules))
                    throw new Exception("Tool level cap failed.");
                DigJournal.Write(path,42,Array.Empty<DigCommand>(),bag);
                DigJournal.Read(path,42,out var copy);
                if (copy.Bore(0).Remaining!=39 || copy.Bore(0).Point!=bag.Bore(0).Point ||
                    copy.Bore(0).Direction!=Vector3.down || copy.Bore(1).Misses!=2)
                    throw new Exception("Route lost on reload.");
                copy.StepBore(1,false);
                if (copy.Bore(1).Remaining!=0 || copy.Bore(0).Remaining!=39)
                    throw new Exception("Independent bore stop failed.");
                foreach (Machine part in Enum.GetValues(typeof(Machine)))
                    if (copy.MachineLevel(part)!=3) throw new Exception("Equipment rank lost.");
                if (copy.SelectedSlot!=5 || copy.OwnedTools!=6 || copy.Rank(0)!=5 || copy.Rank(5)!=10 ||
                    copy.SalePrice(Mineral.Crystal,rules)!=220 || copy.MovementFactor!=1.5f || !copy.SkiffReady || copy.LiftLevel!=3 || !copy.CrawlerReady || copy.Coins!=bag.Coins ||
                    !copy.Parked || copy.ParkingYaw!=83 || copy.ParkingPoint!=bag.ParkingPoint)
                    throw new Exception("Equipment did not survive reload.");
            }
            finally
            {
                File.Delete(path);
                File.Delete(path+".tmp");
                File.Delete(path+".bak");
            }
        }

        private static void CheckLegacy(string path,MiningState bag)
        {
            DigJournal.Write(path,42,Array.Empty<DigCommand>(),bag);
            byte[] current=File.ReadAllBytes(path);
            using var sha=System.Security.Cryptography.SHA256.Create();
            int[] sizes={0,0,MiningState.PreviousBytes,MiningState.ToolBytes,MiningState.ParkingBytes,MiningState.VehicleBytes,MiningState.BootsBytes,MiningState.TradeBytes,MiningState.TradeBytes,MiningState.IndustryBytes};
            for (int version=9;version>=1;version--)
            {
                current[3]=(byte)('0'+version);
                int length=12+sizes[version];
                using (var file=File.Create(path))
                {
                    file.Write(current,0,length);
                    file.Write(sha.ComputeHash(current,0,length),0,32);
                }
                DigJournal.Read(path,42,out var migrated);
                if (migrated.OwnedTools!=3 || migrated.SelectedSlot!=(version>=3 ? 2 : 0) ||
                    migrated.Level(Upgrade.CrystalTrade)!=(version>=7 ? 5 : 0) || migrated.Bore(0).Remaining!=0 || migrated.MovementFactor!=(version>=6 ? 1.5f : 1f) || migrated.Parked!=(version>=4) || migrated.CrawlerReady!=(version>=2 && version<5) ||
                    migrated.Rank(2)!=(version>=2 ? 5 : 0) || migrated.SkiffReady)
                    throw new Exception($"DTM{version} migration removed equipment.");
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
