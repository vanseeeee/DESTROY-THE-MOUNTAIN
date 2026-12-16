using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    // Commands are stored in mountain-local metres. Bump the format when changing
    // the generator, density rules, spacing or the interpretation of a strike.
    internal static class DigJournal
    {
        private const int LegacyMagic = 0x314D5444; // DTM1
        private const int InventoryMagic = 0x324D5444; // DTM2 with mining inventory
        private const int ToolMagic = 0x334D5444; // DTM3 includes tool ownership and selection
        private const int ParkingMagic = 0x344D5444; // DTM4 includes the parked crawler
        private const int VehicleMagic = 0x354D5444; // DTM5 per-tool upgrades and vehicles
        private const int BootsMagic = 0x364D5444; // DTM6 shared boots
        private const int TradeMagic = 0x374D5444; // DTM7 crystal trade
        private const int CaveMagic = 0x384D5444; // DTM8 natural caves, replay older strikes on new terrain
        private const int IndustryMagic = 0x394D5444; // DTM9 equipment ranks and active bore routes
        private const int Magic = 0x424D5444; // DTMB (11), individual contributions
        private const int StatsMagic = 0x414D5444; // DTMA (10), campaign stats and player skills
        private const int Header = 12;
        private const int Record = 20;
        private const int Digest = 32;
        private const int MaxCommands = 500000;

        public static void Write(string path, int seed, IReadOnlyList<DigCommand> commands, MiningState inventory)
        {
            var bytes=Encode(seed,commands,inventory);
            string temp = path + ".tmp";
            using (var file = File.Create(temp))
            {
                file.Write(bytes,0,bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }

        internal static byte[] Encode(int seed,IReadOnlyList<DigCommand> commands,MiningState inventory)
        {
            if (commands.Count > MaxCommands) throw new InvalidDataException("Excavation journal is full.");
            using var buffer = new MemoryStream(Header + Record * commands.Count + MiningState.SaveBytes + Digest);
            using var writer = new BinaryWriter(buffer);
            writer.Write(Magic);
            writer.Write(seed);
            writer.Write(commands.Count);
            foreach (var command in commands)
            {
                Validate(command.Center, command.Radius, command.Strength);
                writer.Write(command.Center.x);
                writer.Write(command.Center.y);
                writer.Write(command.Center.z);
                writer.Write(command.Radius);
                writer.Write(command.Strength);
            }
            inventory.Write(writer);
            using var sha = SHA256.Create();
            writer.Write(sha.ComputeHash(buffer.GetBuffer(), 0, (int)buffer.Length));
            writer.Flush();
            // The format has a fixed record size. Keep the one allocated buffer.
            if (buffer.Length != buffer.Capacity) throw new InvalidDataException("Unexpected journal layout.");
            return buffer.GetBuffer();
        }

        public static List<DigCommand> Read(string path, int seed, out MiningState inventory)
        {
            long length = new FileInfo(path).Length;
            if (length < Header + Digest || length > Header + Digest + MaxCommands * Record + MiningState.SaveBytes)
                throw new InvalidDataException("Invalid excavation file size.");
            return Decode(File.ReadAllBytes(path),seed,out inventory);
        }

        internal static List<DigCommand> Decode(byte[] bytes,int seed,out MiningState inventory)
        {
            if (bytes.Length < Header + Digest || bytes.Length > Header + Digest + MaxCommands * Record + MiningState.SaveBytes)
                throw new InvalidDataException("Invalid snapshot length.");
            int payload = bytes.Length - Digest;
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(bytes, 0, payload);
            for (int i = 0; i < hash.Length; i++)
                if (hash[i] != bytes[payload+i]) throw new InvalidDataException("Damaged excavation data.");

            using var reader = new BinaryReader(new MemoryStream(bytes));
            int format = reader.ReadInt32();
            int extra = format switch
            {
                LegacyMagic => 0,
                InventoryMagic => MiningState.PreviousBytes,
                ToolMagic => MiningState.ToolBytes,
                ParkingMagic => MiningState.ParkingBytes,
                VehicleMagic => MiningState.VehicleBytes,
                BootsMagic => MiningState.BootsBytes,
                TradeMagic => MiningState.TradeBytes,
                CaveMagic => MiningState.TradeBytes,
                IndustryMagic => MiningState.IndustryBytes,
                StatsMagic => MiningState.StatsBytes,
                Magic => MiningState.SaveBytes,
                _ => -1
            };
            if (extra < 0 || reader.ReadInt32() != seed)
                throw new InvalidDataException("Incompatible mountain or seed.");
            int count = reader.ReadInt32();
            if ((uint)count > MaxCommands || payload != Header + count * Record + extra)
                throw new InvalidDataException("Invalid strike count.");
            var commands = new List<DigCommand>(count);
            for (int i = 0; i < count; i++)
            {
                var point = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                float radius = reader.ReadSingle(), strength = reader.ReadSingle();
                Validate(point, radius, strength);
                commands.Add(new DigCommand(point, radius, strength));
            }
            inventory = format == LegacyMagic ? MiningState.LegacyInventory() : MiningState.Read(reader, extra);
            return commands;
        }

        internal static void Validate(Vector3 point, float radius, float strength)
        {
            if (!(Mathf.Abs(point.x) <= 600 && Mathf.Abs(point.z) <= 600 && point.y >= -64 &&
                point.y <= 700 && radius >= .05f && radius <= 64 && strength > 0 && strength <= 10000))
                throw new InvalidDataException("Invalid excavation command.");
        }
    }
}
