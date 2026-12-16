using System;
using System.IO;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    // Keep these positions stable. They define the order of the save records.
    public enum Mineral { Soil, Stone, Coal, Iron, Gold, Diamond, Crystal }
    public enum Upgrade { Head, Speed, Pack, Boots, CrystalTrade, Reach, Jump }

    [Serializable]
    public sealed class MiningBalance
    {
        public int soil = 1, stone = 2, coal = 5, iron = 9, gold = 22, diamond = 55, crystal = 110;
        public int[] toolPrices = { 0, 11500, 54000, 240000, 1100000, 4700000 };
        public int[] upgradeScale = { 1, 5, 23, 100, 440, 900 };
        public int initialCapacity = 320;
        public int[] headCosts = { 320, 920, 1800, 3600, 6900 };
        public int[] speedCosts = { 260, 730, 1550, 3100, 5900 };
        public int[] packCosts = { 380, 1850, 11900 };
        public int[] bootsCosts = { 600, 2400, 9600, 38000, 150000 };
        public int[] crystalTradeCosts = { 1200, 5500, 24000, 95000, 380000 };
        public int[] reachCosts = { 1350, 7800, 39000, 165000, 650000 };
        public int[] jumpCosts = { 800, 3600, 16000, 72000, 290000 };
        public int[] milestoneRewards = { 300000, 500000, 800000, 1100000, 1500000,
            1900000, 2400000, 3000000, 3800000, 5000000 };
        public float liftPeriod=1.52f, laserPeriod=.53f, arrayPeriod=2.45f;
        public float LiftDelay(int level) => Math.Max(.15f,liftPeriod-.12f*level);
        public int Reward(int step) => milestoneRewards!=null && step>0 && step<=milestoneRewards.Length
            ? Math.Max(0,milestoneRewards[step-1]) : 0;
        public int crawlerCost = 1800000;
        public int skiffCost = 4200000;
        public int[] liftCosts = { 7500000, 14500000, 22500000 };
        public int[] cutterCosts = { 900000, 2100000, 4800000 };
        public int[] laserCosts = { 1800000, 4100000, 7900000 };
        public int[] arrayCosts = { 3500000, 7000000, 14000000 };
        public int[] boreCosts = { 650000, 1600000, 3500000 };

        public int ToolCost(int slot) => slot==0 ? 0 : Math.Max(1,toolPrices[slot]);
        public int VehicleCost(int id,int level) => Math.Max(1,id==0 ? crawlerCost :
            id==1 ? skiffCost : liftCosts[level]);

        public int Price(Mineral mineral)
        {
            int value = mineral switch
            {
                Mineral.Soil => soil, Mineral.Stone => stone, Mineral.Coal => coal,
                Mineral.Iron => iron, Mineral.Gold => gold, Mineral.Diamond => diamond,
                Mineral.Crystal => crystal, _ => throw new ArgumentOutOfRangeException(nameof(mineral))
            };
            return Mathf.Clamp(value, 1, 1000000);
        }

        internal int[] Costs(Upgrade item) => item switch
        {
            Upgrade.Reach => reachCosts, Upgrade.Jump => jumpCosts,
            Upgrade.Head => headCosts, Upgrade.Speed => speedCosts, Upgrade.Pack => packCosts,
            Upgrade.Boots => bootsCosts, Upgrade.CrystalTrade => crystalTradeCosts,
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };
    }

    public sealed partial class MiningState
    {
        internal const int Kinds = 7;
        internal const int PreviousBytes = sizeof(long) + (Kinds + 3) * sizeof(int);
        internal const int ToolBytes = PreviousBytes + 2;
        internal const int ParkingBytes = ToolBytes + 1 + 4*sizeof(float);
        internal const int VehicleBytes = ParkingBytes + (ToolCount-1)*2 + 3;
        public const int ToolCount = 6;
        public const int Gate = 5;
        public const int AxisLimit = 5;
        internal const int BootsBytes = VehicleBytes + 1;
        internal const int TradeBytes = BootsBytes + 1;
        internal const int IndustryBytes = TradeBytes + 4 + 2*(6*sizeof(float)+2);
        internal const int StatsBytes = IndustryBytes + CampaignBytes;
        internal const int SaveBytes = StatsBytes + CrewBytes;
        public const int TradeLimit = 5;
        public const int TradePercent = 20;
        private int crystalTrade;
        public const int BootsLimit = 5;
        public const int StepPercent = 10;
        private int boots;
        public float MovementFactor => 1f + boots * StepPercent / 100f;
        public const int PackLimit = 3;
        public const int LiftLimit = 3;
        private readonly int[] cargo = new int[Kinds];
        private readonly int[] heads = new int[ToolCount], rates = new int[ToolCount];
        private int pack;

        // Slots unlock in order. Only the unlocked prefix is valid for selection.
        public int OwnedTools { get; private set; } = 1;
        public int SelectedSlot { get; private set; }

        public bool CrawlerReady { get; private set; }
        public bool SkiffReady { get; private set; }
        public int LiftLevel { get; private set; }
        public int Rank(int slot) => heads[slot]+rates[slot];
        public bool CanUnlock(int slot) => slot>0 && slot<ToolCount && slot==OwnedTools && Rank(slot-1)>=Gate;
        public bool CanBuyVehicle(int id) => id switch
        {
            0 => !CrawlerReady && AutoSell && Rank(3)>=Gate,
            1 => !SkiffReady && AutoSell && Rank(4)>=Gate,
            2 => SkiffReady && LiftLevel<LiftLimit,
            _ => false
        };

        public bool BuyVehicle(int id,MiningBalance rules)
        {
            if (!CanBuyVehicle(id)) return false;
            int price=rules.VehicleCost(id,LiftLevel);
            if (Coins<price) return false;
            Coins-=price;
            if (id==0) CrawlerReady=true;
            else if (id==1) SkiffReady=true;
            else LiftLevel++;
            Revision++;
            return true;
        }

        internal bool Parked { get; private set; }
        internal Vector3 ParkingPoint { get; private set; }
        internal float ParkingYaw { get; private set; }

        internal void Park(Vector3 point, float angle)
        {
            if (Parked && Vector3.Distance(ParkingPoint,point) < .02f && Mathf.Abs(ParkingYaw-angle) < .1f)
                return;
            Parked = true;
            ParkingPoint = point;
            ParkingYaw = angle;
            Revision++;
        }

        public bool SelectTool(int slot)
        {
            if ((uint)slot >= OwnedTools) return false;
            if (slot != SelectedSlot)
            {
                SelectedSlot = slot;
                Revision++;
            }
            return true;
        }

        public void CycleTool(float scroll)
        {
            if (scroll != 0) SelectTool((SelectedSlot + OwnedTools + (scroll > 0 ? -1 : 1)) % OwnedTools);
        }

        public bool BuyTool(int slot, MiningBalance rules)
        {
            if (!CanUnlock(slot)) return false;
            int price = rules.ToolCost(slot);
            if (Coins < price) return false;
            Coins -= price;
            OwnedTools++;
            return SelectTool(slot);
        }

        internal static MiningState LegacyInventory() => new MiningState { OwnedTools = 3 };

        public long Coins { get; private set; }
        public int Load { get; private set; }
        public int Revision { get; private set; }
        public int Amount(Mineral kind) => cargo[(int)kind];
        internal int PickLevel => heads[0];
        public int Level(Upgrade item) => item switch
        {
            Upgrade.Reach => reach, Upgrade.Jump => jump,
            Upgrade.Boots => boots,
            Upgrade.CrystalTrade => crystalTrade,
            Upgrade.Pack => pack,
            Upgrade.Head => heads[SelectedSlot],
            Upgrade.Speed => rates[SelectedSlot],
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };

        public static int Limit(Upgrade item) => item switch
        {
            Upgrade.Boots => BootsLimit,
            Upgrade.CrystalTrade => TradeLimit,
            Upgrade.Pack => PackLimit,
            _ => AxisLimit
        };
        public bool AutoSell => pack == PackLimit;
        public int Capacity(MiningBalance rules) => Mathf.Clamp(rules.initialCapacity, 100, 1000000) << Level(Upgrade.Pack);
        internal float RadiusFor(int slot) => 1f + .076f * heads[slot];
        internal float StrengthFor(int slot) => 1f + .11f * heads[slot];
        internal float SpeedFor(int slot) => 1f + .12f * rates[slot];
        public float RadiusFactor => RadiusFor(SelectedSlot);
        public float StrengthFactor => StrengthFor(SelectedSlot);
        public float SpeedFactor => SpeedFor(SelectedSlot);

        internal void Collect(int[] loot)
        {
            for (int i = 0; i < Kinds; i++)
            {
                cargo[i] += loot[i];
                Load += loot[i];
            }
            Revision++;
        }

        internal bool CanCollect(int amount, MiningBalance rules)
        {
            int free = Capacity(rules) - Load;
            return AutoSell || (free > 0 && amount <= free);
        }

        // Called only for a committed strike. Ship the entire batch, including any
        // overflow, without ever putting more than capacity in a saved inventory.
        internal long Deposit(int[] loot, int amount, MiningBalance rules)
        {
            if (AutoSell && amount > 0 && amount >= Capacity(rules) - Load)
            {
                long revenue = Value(rules) + PriceOf(loot,rules);
                ClearCargo(revenue);
                return revenue;
            }
            if (amount > 0) Collect(loot);
            return 0;
        }

        public long Value(MiningBalance rules) => PriceOf(cargo,rules);

        public int SalePrice(Mineral kind, MiningBalance rules)
        {
            int price=rules.Price(kind);
            if (kind!=Mineral.Crystal) return price;
            return price + (price * crystalTrade * TradePercent + 50) / 100;
        }

        private long PriceOf(int[] items, MiningBalance rules)
        {
            long sum = 0;
            for (int i = 0; i < Kinds; i++) sum += (long)items[i] * SalePrice((Mineral)i,rules);
            return sum;
        }

        public long Sell(MiningBalance rules)
        {
            long sum = Value(rules);
            if (sum == 0) return 0;
            ClearCargo(sum);
            return sum;
        }

        private void ClearCargo(long sum)
        {
            Coins += sum;
            Sales += sum;
            Shipments++;
            Array.Clear(cargo, 0, cargo.Length);
            Load = 0;
            Revision++;
        }

        public int NextCost(Upgrade item, MiningBalance rules)
        {
            int level = Level(item);
            int[] costs = rules.Costs(item);
            if (level >= Limit(item) || costs == null || level >= costs.Length) return 0;
            int scale=item==Upgrade.Head || item==Upgrade.Speed ? Math.Max(1,rules.upgradeScale[SelectedSlot]) : 1;
            return (int)Math.Min(int.MaxValue,(long)Math.Max(1,costs[level])*scale);
        }

        public bool Buy(Upgrade item, MiningBalance rules)
        {
            int cost = NextCost(item, rules);
            if (cost == 0 || Coins < cost) return false;
            Coins -= cost;
            if (item==Upgrade.Reach) reach++;
            else if (item==Upgrade.Jump) jump++;
            else if (item==Upgrade.CrystalTrade) crystalTrade++;
            else if (item==Upgrade.Boots) boots++;
            else if (item==Upgrade.Pack) pack++;
            else if (item==Upgrade.Head) heads[SelectedSlot]++;
            else rates[SelectedSlot]++;
            Revision++;
            return true;
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Coins);
            foreach (int value in cargo) writer.Write(value);
            writer.Write(heads[0]);
            writer.Write(rates[0]);
            writer.Write(pack);
            writer.Write((byte)OwnedTools);
            writer.Write((byte)SelectedSlot);
            writer.Write(Parked);
            writer.Write(ParkingPoint.x);
            writer.Write(ParkingPoint.y);
            writer.Write(ParkingPoint.z);
            writer.Write(ParkingYaw);
            for (int i=1;i<ToolCount;i++)
            {
                writer.Write((byte)heads[i]);
                writer.Write((byte)rates[i]);
            }
            writer.Write(CrawlerReady);
            writer.Write(SkiffReady);
            writer.Write((byte)LiftLevel);
            writer.Write((byte)boots);
            writer.Write((byte)crystalTrade);
            WriteIndustry(writer);
            WriteCampaign(writer);
            WriteCrew(writer);
        }

        internal static MiningState Read(BinaryReader reader, int bytes)
        {
            var state = new MiningState { Coins = reader.ReadInt64() };
            if (state.Coins < 0 || state.Coins > 1000000000000000L) throw new InvalidDataException("Invalid balance.");
            for (int i = 0; i < Kinds; i++)
            {
                int value = reader.ReadInt32();
                if (value < 0 || value > 8000000 - state.Load) throw new InvalidDataException("Invalid cargo.");
                state.cargo[i] = value;
                state.Load += value;
            }
            bool current=bytes>=VehicleBytes;
            state.heads[0]=reader.ReadInt32();
            state.rates[0]=reader.ReadInt32();
            state.pack=reader.ReadInt32();
            int limit=current ? AxisLimit : 3;
            if ((uint)state.heads[0]>limit || (uint)state.rates[0]>limit || (uint)state.pack>PackLimit)
                throw new InvalidDataException("Invalid equipment level.");
            bool hasTools = bytes >= ToolBytes;
            state.OwnedTools = hasTools ? reader.ReadByte() : 3;
            state.SelectedSlot = hasTools ? reader.ReadByte() : 0;
            if (state.OwnedTools < 1 || state.OwnedTools > (current ? ToolCount : 3) || state.SelectedSlot >= state.OwnedTools)
                throw new InvalidDataException("Invalid tool inventory.");
            if (bytes >= ParkingBytes)
            {
                int parked = reader.ReadByte();
                var point = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                float yaw = reader.ReadSingle();
                if (parked > 1 || !(Mathf.Abs(point.x) <= 560 && Mathf.Abs(point.z) <= 560 &&
                    point.y >= -10 && point.y <= 700 && Mathf.Abs(yaw) <= 361))
                    throw new InvalidDataException("Invalid crawler position.");
                state.Parked = parked == 1;
                state.ParkingPoint = point;
                state.ParkingYaw = yaw;
            }
            if (current)
            {
                for (int i=1;i<ToolCount;i++)
                {
                    state.heads[i]=reader.ReadByte();
                    state.rates[i]=reader.ReadByte();
                    if (state.heads[i]>AxisLimit || state.rates[i]>AxisLimit || (i>=state.OwnedTools && state.Rank(i)!=0))
                        throw new InvalidDataException("Invalid individual tool rank.");
                }
                int crawler=reader.ReadByte(), skiff=reader.ReadByte();
                state.LiftLevel=reader.ReadByte();
                if (crawler>1 || skiff>1 || state.LiftLevel>LiftLimit || (skiff==0 && state.LiftLevel!=0) ||
                    ((crawler!=0 || skiff!=0) && !state.AutoSell))
                    throw new InvalidDataException("Invalid vehicle inventory.");
                state.CrawlerReady=crawler!=0;
                state.SkiffReady=skiff!=0;
            }
            else
            {
                // In DTM2–4 the two performance upgrades applied to every owned tool.
                for (int i=1;i<state.OwnedTools;i++)
                {
                    state.heads[i]=state.heads[0];
                    state.rates[i]=state.rates[0];
                }
                state.CrawlerReady=state.OwnedTools==3 && state.AutoSell;
            }
            if (bytes>=BootsBytes)
            {
                state.boots=reader.ReadByte();
                if (state.boots>BootsLimit) throw new InvalidDataException("Invalid boots level.");
            }
            if (bytes>=TradeBytes)
            {
                state.crystalTrade=reader.ReadByte();
                if (state.crystalTrade>TradeLimit) throw new InvalidDataException("Invalid crystal trade level.");
            }
            if (bytes>=IndustryBytes) state.ReadIndustry(reader);
            if (bytes>=StatsBytes) state.ReadCampaign(reader);
            if (bytes>=SaveBytes) state.ReadCrew(reader);
            return state;
        }
    }
}
