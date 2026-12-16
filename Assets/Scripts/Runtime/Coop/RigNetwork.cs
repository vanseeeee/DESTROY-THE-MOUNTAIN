using System;
using System.IO;
using DestroyTheMountain.Mountain;
using DestroyTheMountain.Player;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    internal sealed partial class LanSession
    {
        internal int Driver { get; private set; }=-1;
        internal bool Flying, Cutting;
        internal int Module;
        internal bool SeatGranted;
        internal Action<Vector3,Vector3,bool> Beam;
        private static readonly Vector3 Garage=new Vector3(-10,0,-440);
        private Vector3 Rig => World.Inventory.Parked ? World.Inventory.ParkingPoint : Garage;

        internal void Seat(bool enter)
        {
            if (Hosting)
            {
                if (enter && Driver<0 && World.Inventory.CrawlerReady) Driver=0;
                if (!enter && Driver==0) Driver=-1;
                return;
            }
            SeatGranted=false;
            Begin(Kind.Seat);
            writer.Write(enter);
            Send(0);
        }

        private void Claim(int id,bool enter)
        {
            if (!enter)
            {
                if (Driver==id) Driver=-1;
                return;
            }
            var p=Players[id];
            bool grant=Driver<0 && p.Visible && !p.Flying && World.Inventory.CrawlerReady &&
                Vector3.Distance(p.Position,Rig)<5.5f;
            if (grant) Driver=id;
            Begin(Kind.Seat);
            writer.Write(grant);
            Send(id);
        }

        // Driver simulates the wheels against nearby colliders. The host owns the
        // seat and accepts only bounded poses from its occupant, including recall.
        private void ReadRig(BinaryReader r,int id)
        {
            Vector3 point=Point(r);
            float angle=r.ReadSingle();
            if (Driver!=id) return;
            if (!(Mathf.Abs(point.x)<=560 && Mathf.Abs(point.z)<=560 && point.y>=-10 &&
                point.y<=700 && Mathf.Abs(angle)<=361)) throw new InvalidDataException("Позиция буровой");
            if (Vector3.Distance(point,Players[id].Position)>3) return;
            World.Inventory.Park(point,angle);
        }

        internal void Launch(Vector3 point,Vector3 direction)
        {
            Begin(Kind.Bore);
            WritePoint(point);
            WritePoint(direction);
            Send(0);
        }

        private void LaunchRemote(int id,Vector3 point,Vector3 direction)
        {
            var bag=World.Inventory;
            var p=Players[id];
            if (!p.Visible || Driver==id || !bag.CrawlerReady ||
                Vector3.Distance(p.Position,point)>(p.Flying ? 37 : 23)) return;
            if (!bag.LaunchBore(0,point,direction) && !bag.LaunchBore(1,point,direction))
            {
                Begin(Kind.Busy);
                Send(id);
            }
        }

        // Modes 0..2 are the crawler heads, 3 is the airborne platform.
        internal void Pulse(int mode,Vector3 contact,Vector3 direction)
        {
            Begin(Kind.Pulse);
            writer.Write((byte)mode);
            WritePoint(contact);
            WritePoint(direction);
            Send(0);
        }

        internal void Flash(Vector3 from,Vector3 to,bool heavy,int except=0)
        {
            Begin(Kind.Flash);
            WritePoint(from);
            WritePoint(to);
            writer.Write(heavy);
            Broadcast(except);
            if (except!=0) Beam?.Invoke(from,to,heavy);
        }

        private void PulseRemote(int id,int mode,Vector3 contact,Vector3 direction)
        {
            var p=Players[id];
            var peer=peers[id];
            var bag=World.Inventory;
            bool lift=mode==3;
            if (!p.Visible || clock<peer.NextStrike || !(Mathf.Abs(Vector3.Dot(direction,direction)-1)<.001f)) return;
            if (lift)
            {
                if (!bag.SkiffReady || !p.Flying || Driver==id) return;
            }
            else if (Driver!=id || !bag.CrawlerReady || mode!=p.Module ||
                mode>IndustrialTools.Available(World.RemovedSamples,World.InitialSamples)) return;

            var origin=(lift ? p.Position : Rig)+Vector3.up*(lift ? 1.6f : 2.68f);
            if (!(Vector3.Distance(origin,contact)<=(mode==0 ? 8 : 36))) return;
            int level=lift ? bag.LiftLevel : bag.MachineLevel((Machine)mode);
            var rules=World.Balance;
            float radius=lift ? 14+5*level : MiningState.Radius((Machine)mode,level);
            float delay=lift ? rules.LiftDelay(level) : (mode==0 ? .22f :
                Mathf.Max(.1f,mode==1 ? rules.laserPeriod : rules.arrayPeriod))/MiningState.Rate(level);
            peer.NextStrike=clock+delay*.9f;
            var center=contact+direction*(mode==0 ? 1.5f : radius*.34f);
            SyncWorld(0);
            if (World.Mine(new DigCommand(center,radius,mode==0 ? 16+3*level : radius*1.7f),id)
                !=DestructibleMountain.StrikeResult.Hit) return;
            SyncWorld(id);
            Impact?.Invoke(contact);
            if (mode!=0) Flash(origin,contact,mode==2,id);
        }
    }
}
