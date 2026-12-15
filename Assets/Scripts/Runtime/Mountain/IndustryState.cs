using System;
using System.IO;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    // Stable ordering for the four equipment records in DTM9.
    internal enum Machine { Cutter, Laser, Array, Bores }

    public sealed partial class MiningState
    {
        internal const int MachineLimit=3;
        private readonly byte[] machineLevels=new byte[4];
        internal int MachineLevel(Machine machine) => machineLevels[(int)machine];
        internal static float Radius(Machine machine,int level) => machine switch
        {
            Machine.Cutter=>11+2*level, Machine.Laser=>13+2*level,
            Machine.Array=>26+3*level, _=>4.7f+.7f*level
        };
        internal static float Rate(int level) => 1+.12f*level;
        internal static float BorePeriod(int level) => .85f-.1f*level;
        internal static int Steps(int level) => 16+8*level;
        internal int BoreSteps => Steps(MachineLevel(Machine.Bores));

        internal bool CanTune(Machine machine,int available)
        {
            if (!CrawlerReady || MachineLevel(machine)>=MachineLimit) return false;
            return machine==Machine.Bores || (int)machine<=available;
        }

        internal int TunePrice(Machine machine,MiningBalance rules)
        {
            int[] costs=machine switch
            {
                Machine.Cutter=>rules.cutterCosts, Machine.Laser=>rules.laserCosts,
                Machine.Array=>rules.arrayCosts, _=>rules.boreCosts
            };
            int level=MachineLevel(machine);
            return level<MachineLimit ? Math.Max(1,costs[level]) : 0;
        }

        internal bool Tune(Machine machine,int available,MiningBalance rules)
        {
            if (!CanTune(machine,available)) return false;
            int price=TunePrice(machine,rules);
            if (Coins<price) return false;
            Coins-=price;
            machineLevels[(int)machine]++;
            Revision++;
            return true;
        }

        internal sealed class Route
        {
            internal Vector3 Point, Direction;
            internal int Remaining, Misses;
        }

        private readonly Route[] routes={new Route(),new Route()};
        internal Route Bore(int slot) => routes[slot];

        internal bool LaunchBore(int slot,Vector3 start,Vector3 direction)
        {
            var job=routes[slot];
            if (!CrawlerReady || job.Remaining>0 || !InBounds(start) ||
                !(Mathf.Abs(Vector3.Dot(direction,direction)-1)<.001f)) return false;
            job.Point=start;
            job.Direction=direction;
            job.Misses=0;
            job.Remaining=BoreSteps;
            Revision++;
            return true;
        }

        internal void StepBore(int slot,bool hit)
        {
            var job=routes[slot];
            if (job.Remaining==0) return;
            job.Misses=hit ? 0 : job.Misses+1;
            var next=job.Point+job.Direction*3.6f;
            if (--job.Remaining==0 || job.Misses>=3 || !InBounds(next)) routes[slot]=new Route();
            else job.Point=next;
            Revision++;
        }

        private static bool InBounds(Vector3 p) => Mathf.Abs(p.x)<=504 && Mathf.Abs(p.z)<=504 &&
            p.y>=-5 && p.y<=620;

        private void WriteIndustry(BinaryWriter writer)
        {
            writer.Write(machineLevels);
            foreach (var job in routes)
            {
                writer.Write(job.Point.x);
                writer.Write(job.Point.y);
                writer.Write(job.Point.z);
                writer.Write(job.Direction.x);
                writer.Write(job.Direction.y);
                writer.Write(job.Direction.z);
                writer.Write((byte)job.Remaining);
                writer.Write((byte)job.Misses);
            }
        }

        private void ReadIndustry(BinaryReader reader)
        {
            for (int i=0;i<machineLevels.Length;i++)
            {
                int level=reader.ReadByte();
                if (level>MachineLimit || (!CrawlerReady && level!=0))
                    throw new InvalidDataException("Invalid industrial upgrade.");
                machineLevels[i]=(byte)level;
            }
            foreach (var job in routes)
            {
                job.Point=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                job.Direction=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                job.Remaining=reader.ReadByte();
                job.Misses=reader.ReadByte();
                float length=Vector3.Dot(job.Direction,job.Direction);
                if (!InBounds(job.Point) || job.Remaining>BoreSteps || job.Misses>2 ||
                    (job.Remaining==0 ? length!=0 || job.Misses!=0 : !CrawlerReady || !(Mathf.Abs(length-1)<.001f)))
                    throw new InvalidDataException("Invalid automatic bore route.");
            }
        }
    }
}
