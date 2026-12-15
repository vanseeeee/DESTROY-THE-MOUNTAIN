using System;
using System.IO;

namespace DestroyTheMountain.Mountain
{
    public sealed partial class MiningState
    {
        internal const int CampaignBytes = 2 + 3*sizeof(int) + 2*sizeof(long);
        private byte reach, jump;
        public float ReachBonus => reach*.75f;
        public float JumpFactor => 1+jump*.15f;
        public int PlayedSeconds { get; private set; }
        public int ProductiveHits { get; private set; }
        public int Shipments { get; private set; }
        public long Sales { get; private set; }
        public long Bonuses { get; private set; }

        internal void Second()
        {
            PlayedSeconds++;
            // Avoid an inventory packet every frame. Manual saves always write current time.
            Revision++;
        }

        internal static int Stage(int removed,int total) =>
            total<=0 ? 0 : (int)Math.Min(10,10L*removed/total);

        // Only a committed strike may cross a boundary. Replaying a journal or
        // applying replicated geometry never credits income a second time.
        internal void RecordStrike(int before,int after,int total,MiningBalance rules)
        {
            if (after<=before || total<=0) return;
            ProductiveHits++;
            for (int step=Stage(before,total)+1;step<=Stage(after,total);step++)
            {
                int reward=rules.Reward(step);
                Coins+=reward;
                Bonuses+=reward;
            }
            Revision++;
        }

        private void WriteCampaign(BinaryWriter writer)
        {
            writer.Write(reach);
            writer.Write(jump);
            writer.Write(PlayedSeconds);
            writer.Write(ProductiveHits);
            writer.Write(Shipments);
            writer.Write(Sales);
            writer.Write(Bonuses);
        }

        private void ReadCampaign(BinaryReader reader)
        {
            reach=reader.ReadByte();
            jump=reader.ReadByte();
            PlayedSeconds=reader.ReadInt32();
            ProductiveHits=reader.ReadInt32();
            Shipments=reader.ReadInt32();
            Sales=reader.ReadInt64();
            Bonuses=reader.ReadInt64();
            if (reach>AxisLimit || jump>AxisLimit || PlayedSeconds<0 || ProductiveHits<0 ||
                Shipments<0 || Sales<0 || Sales>1000000000000000L || Bonuses<0 || Bonuses>10L*int.MaxValue)
                throw new InvalidDataException("Invalid campaign stats.");
        }
    }
}
