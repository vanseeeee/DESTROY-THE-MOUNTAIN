using System;
using System.IO;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    // Keep these positions stable. They define the order of the save records.
    public enum Mineral { Soil, Stone, Coal, Iron, Gold, Diamond, Crystal }
    public enum Upgrade { Head, Speed, Pack }

    [Serializable]
    public sealed class MiningBalance
    {
        public int soil = 1, stone = 3, coal = 7, iron = 14, gold = 45, diamond = 120, crystal = 260;
        public int breakerCost = 950, augerCost = 4800;
        public int ToolCost(int slot) => slot switch
        {
            0 => 0, 1 => Math.Max(1,breakerCost), 2 => Math.Max(1,augerCost),
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };

        public int initialCapacity = 180;
        public int[] headCosts = { 240, 4600, 32000 };
        public int[] speedCosts = { 180, 3200, 24000 };
        public int[] packCosts = { 160, 1250, 5400 };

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
            Upgrade.Head => headCosts, Upgrade.Speed => speedCosts, Upgrade.Pack => packCosts,
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };
    }

    public sealed class MiningState
    {
        internal const int Kinds = 7;
        internal const int PreviousBytes = sizeof(long) + (Kinds + 3) * sizeof(int);
        internal const int ToolBytes = PreviousBytes + 2;
        internal const int SaveBytes = ToolBytes + 1 + 4*sizeof(float);
        public const int ToolCount = 3;
        private const int MaxLevel = 3;
        private readonly int[] cargo = new int[Kinds];
        private readonly int[] levels = new int[3];

        // Slots unlock in order. Only the unlocked prefix is valid for selection.
        public int OwnedTools { get; private set; } = 1;
        public int SelectedSlot { get; private set; }

        public bool CrawlerReady => OwnedTools == ToolCount && AutoSell;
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
            if (slot != OwnedTools || slot >= ToolCount) return false;
            int price = rules.ToolCost(slot);
            if (Coins < price) return false;
            Coins -= price;
            OwnedTools++;
            return SelectTool(slot);
        }

        internal static MiningState LegacyInventory() => new MiningState { OwnedTools = ToolCount };

        public long Coins { get; private set; }
        public int Load { get; private set; }
        public int Revision { get; private set; }
        public int Amount(Mineral kind) => cargo[(int)kind];
        public int Level(Upgrade item) => levels[(int)item];
        public bool AutoSell => Level(Upgrade.Pack) == MaxLevel;
        public int Capacity(MiningBalance rules) => Mathf.Clamp(rules.initialCapacity, 100, 1000000) << Level(Upgrade.Pack);
        public float RadiusFactor => 1f + .22f * Level(Upgrade.Head);
        public float StrengthFactor => 1f + .25f * Level(Upgrade.Head);
        public float SpeedFactor => 1f + .4f * Level(Upgrade.Speed);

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

        private static long PriceOf(int[] items, MiningBalance rules)
        {
            long sum = 0;
            for (int i = 0; i < Kinds; i++) sum += (long)items[i] * rules.Price((Mineral)i);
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
            Array.Clear(cargo, 0, cargo.Length);
            Load = 0;
            Revision++;
        }

        public int NextCost(Upgrade item, MiningBalance rules)
        {
            int level = Level(item);
            int[] costs = rules.Costs(item);
            if (level >= MaxLevel || costs == null || level >= costs.Length) return 0;
            return Math.Max(1, costs[level]);
        }

        public bool Buy(Upgrade item, MiningBalance rules)
        {
            int cost = NextCost(item, rules);
            if (cost == 0 || Coins < cost) return false;
            Coins -= cost;
            levels[(int)item]++;
            Revision++;
            return true;
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Coins);
            foreach (int value in cargo) writer.Write(value);
            foreach (int level in levels) writer.Write(level);
            writer.Write((byte)OwnedTools);
            writer.Write((byte)SelectedSlot);
            writer.Write(Parked);
            writer.Write(ParkingPoint.x);
            writer.Write(ParkingPoint.y);
            writer.Write(ParkingPoint.z);
            writer.Write(ParkingYaw);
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
            for (int i = 0; i < state.levels.Length; i++)
            {
                int level = reader.ReadInt32();
                if ((uint)level > MaxLevel) throw new InvalidDataException("Invalid equipment level.");
                state.levels[i] = level;
            }
            bool hasTools = bytes >= ToolBytes;
            state.OwnedTools = hasTools ? reader.ReadByte() : ToolCount;
            state.SelectedSlot = hasTools ? reader.ReadByte() : 0;
            if (state.OwnedTools < 1 || state.OwnedTools > ToolCount || state.SelectedSlot >= state.OwnedTools)
                throw new InvalidDataException("Invalid tool inventory.");
            if (bytes == SaveBytes)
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
            return state;
        }
    }
}
