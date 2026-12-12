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
        public int initialCapacity = 180;
        public int[] headCosts = { 240, 1100, 3600 };
        public int[] speedCosts = { 180, 850, 2700 };
        public int[] packCosts = { 160, 750, 2400 };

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
        internal const int SaveBytes = sizeof(long) + (Kinds + 3) * sizeof(int);
        private const int MaxLevel = 3;
        private readonly int[] cargo = new int[Kinds];
        private readonly int[] levels = new int[3];

        public long Coins { get; private set; }
        public int Load { get; private set; }
        public int Revision { get; private set; }
        public int Amount(Mineral kind) => cargo[(int)kind];
        public int Level(Upgrade item) => levels[(int)item];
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

        public long Value(MiningBalance rules)
        {
            long sum = 0;
            for (int i = 0; i < Kinds; i++) sum += (long)cargo[i] * rules.Price((Mineral)i);
            return sum;
        }

        public long Sell(MiningBalance rules)
        {
            long sum = Value(rules);
            if (sum == 0) return 0;
            Coins += sum;
            Array.Clear(cargo, 0, cargo.Length);
            Load = 0;
            Revision++;
            return sum;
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
        }

        internal static MiningState Read(BinaryReader reader)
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
            return state;
        }
    }
}
