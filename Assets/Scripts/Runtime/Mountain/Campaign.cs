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

        internal const int Bores=4;
        internal const int CrewBytes=(Bores+1)*2*sizeof(int);
        private readonly int[] units=new int[Bores+1], hits=new int[Bores+1];
        internal int Units(int player) => units[player];
        internal int Hits(int player) => hits[player];

        // Without persistent accounts a reused connection slot is a new miner.
        // Earlier work remains in the world total and is shown as previous shifts.
        internal void NewGuest(int slot)
        {
            if (slot<=0 || slot>=Bores) throw new ArgumentOutOfRangeException(nameof(slot));
            if (hits[slot]==0) return;
            hits[slot]=units[slot]=0;
            Revision++;
        }

        private void WriteCrew(BinaryWriter writer)
        {
            for (int i=0;i<=Bores;i++)
            {
                writer.Write(units[i]);
                writer.Write(hits[i]);
            }
        }

        private void ReadCrew(BinaryReader reader)
        {
            long sum=0;
            for (int i=0;i<=Bores;i++)
            {
                units[i]=reader.ReadInt32();
                hits[i]=reader.ReadInt32();
                sum+=hits[i];
                if (hits[i]<0 || hits[i]>units[i] || sum>ProductiveHits)
                    throw new InvalidDataException("Invalid miner contribution.");
            }
        }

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
        internal void RecordStrike(int before,int after,int total,MiningBalance rules,int author=0)
        {
            if (after<=before || total<=0) return;
            units[author]+=after-before;
            hits[author]++;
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
