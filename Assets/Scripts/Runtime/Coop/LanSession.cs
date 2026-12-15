using System;
using System.IO;
using DestroyTheMountain.Mountain;
using DestroyTheMountain.Player;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    // One trusted LAN guest. Only the host awards resources and appends commands.
    internal sealed class LanSession : IDisposable
    {
        private const int Version=0x44544d03;
        private enum Kind : byte { Hello, World, Pose, Request, Dig, Inventory, Sell, Full }
        private readonly LanWire wire=new LanWire();
        private readonly MountainSave save;
        private readonly Vector3 station;
        private readonly MemoryStream output=new MemoryStream();
        private readonly BinaryWriter writer;
        private DestructibleMountain World => save.World;
        private int sequence, revision, pin, guestStrike;
        private float clock, deadline, nextPose, nextStrike;
        private bool havePose;
        internal bool Hosting => wire.Hosting;
        internal bool Ready { get; private set; }
        internal Vector3 Position { get; private set; }
        internal float Yaw { get; private set; }
        internal float Pitch { get; private set; }
        internal int Slot { get; private set; }
        internal bool Visible => havePose && Ready;
        internal Action<Vector3> Impact;
        internal Action PartnerSwing;
        internal Action Full;

        internal LanSession(MountainSave owner,Vector3 counter)
        {
            save=owner;
            station=counter;
            writer=new BinaryWriter(output);
        }

        internal void Listen(int code,bool loopback=false)
        {
            pin=code;
            wire.Listen(loopback);
        }

        internal void Join(string ip,int code)
        {
            wire.Join(ip);
            Begin(Kind.Hello);
            writer.Write(Version);
            writer.Write(code);
            Send();
        }

        private void Begin(Kind type)
        {
            output.Position=0;
            output.SetLength(0);
            writer.Write((byte)type);
        }

        private void WritePoint(Vector3 p)
        {
            writer.Write(p.x);
            writer.Write(p.y);
            writer.Write(p.z);
        }

        private static Vector3 Point(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        private void Send() => wire.Send(output.GetBuffer().AsSpan(0,(int)output.Length));

        internal void Tick(float now,Vector3 feet,float yaw,float pitch,int slot)
        {
            clock=now;
            if (deadline==0) deadline=now+15;
            wire.Tick(Receive);
            if (Hosting && !wire.Connected) { deadline=now+15; return; }
            if (now>deadline) throw new IOException("истекло время подключения");
            if (!Ready) return;
            if (Hosting)
            {
                while (sequence<save.Journal.Count)
                {
                    var edit=save.Journal[sequence++];
                    Begin(Kind.Dig);
                    writer.Write(sequence);
                    writer.Write(sequence==guestStrike);
                    WritePoint(edit.Center);
                    writer.Write(edit.Radius);
                    writer.Write(edit.Strength);
                    Send();
                }
                if (revision!=World.Inventory.Revision)
                {
                    Begin(Kind.Inventory);
                    writer.Write(World.RemovedSamples);
                    World.Inventory.Write(writer);
                    Send();
                    revision=World.Inventory.Revision;
                }
            }
            if (now<nextPose) return;
            nextPose=now+.05f;
            Begin(Kind.Pose);
            WritePoint(feet);
            writer.Write(yaw);
            writer.Write(pitch);
            writer.Write((byte)slot);
            Send();
        }

        internal void Request(Vector3 center,int slot)
        {
            Begin(Kind.Request);
            WritePoint(center);
            writer.Write((byte)slot);
            Send();
        }

        internal void Sell()
        {
            Begin(Kind.Sell);
            Send();
        }

        private void Receive(byte[] data)
        {
            deadline=clock+30;
            using var r=new BinaryReader(new MemoryStream(data));
            Kind type=(Kind)r.ReadByte();
            if (!Ready)
            {
                if (Hosting)
                {
                    if (type!=Kind.Hello || r.ReadInt32()!=Version || r.ReadInt32()!=pin)
                        throw new InvalidDataException("неверный код или версия игры");
                    sequence=save.Journal.Count;
                    revision=World.Inventory.Revision;
                    var snapshot=DigJournal.Encode(World.Seed,save.Journal,World.Inventory);
                    var frame=new byte[1+snapshot.Length];
                    frame[0]=(byte)Kind.World;
                    snapshot.CopyTo(frame,1);
                    wire.Send(frame);
                }
                else
                {
                    if (type!=Kind.World) throw new InvalidDataException("ожидался мир хоста");
                    var history=DigJournal.Decode(r.ReadBytes(data.Length-1),World.Seed,out var inventory);
                    sequence=history.Count;
                    save.Visit(history,inventory);
                }
                Ready=true;
                return;
            }
            switch (type)
            {
                case Kind.Pose:
                    var pos=Point(r);
                    float yaw=r.ReadSingle(), pitch=r.ReadSingle();
                    int tool=r.ReadByte();
                    if (!(Mathf.Abs(pos.x)<=1000 && Mathf.Abs(pos.z)<=1000 && pos.y>=-100 && pos.y<=800 &&
                          Mathf.Abs(yaw)<=361 && Mathf.Abs(pitch)<=361 && tool<MiningState.ToolCount))
                        throw new InvalidDataException("неверная позиция");
                    Position=pos;
                    Yaw=yaw;
                    Pitch=pitch;
                    Slot=tool;
                    havePose=true;
                    break;
                case Kind.Request when Hosting:
                    Strike(Point(r),r.ReadByte());
                    break;
                case Kind.Sell when Hosting:
                    if (havePose && Vector3.Distance(Position,station)<=6) World.Inventory.Sell(World.Balance);
                    break;
                case Kind.Dig when !Hosting:
                    if (r.ReadInt32()!=++sequence) throw new InvalidDataException("пропущен удар");
                    bool mine=r.ReadBoolean();
                    var center=Point(r);
                    float radius=r.ReadSingle(),strength=r.ReadSingle();
                    DigJournal.Validate(center,radius,strength);
                    World.Replicate(new DigCommand(center,radius,strength));
                    Impact?.Invoke(World.transform.TransformPoint(center));
                    if (!mine) PartnerSwing?.Invoke();
                    break;
                case Kind.Inventory when !Hosting:
                    if (r.ReadInt32()!=World.RemovedSamples) throw new InvalidDataException("различается объём горы");
                    World.SetReplicaInventory(MiningState.Read(r,MiningState.SaveBytes));
                    break;
                case Kind.Full when !Hosting:
                    Full?.Invoke();
                    break;
                default: throw new InvalidDataException("неверная команда сети");
            }
        }

        private void Strike(Vector3 center,int slot)
        {
            var bag=World.Inventory;
            if (!havePose || slot>=bag.OwnedTools || clock<nextStrike) return;
            var tool=new ToolCycle((HandTool)slot);
            var eye=Position+Vector3.up*1.6f;
            if (!(Vector3.Distance(eye,center)<=tool.Reach+tool.Advance+2)) return;
            nextStrike=clock+tool.BasePeriod/bag.SpeedFor(slot)*.88f;
            var edit=new DigCommand(center,3.2f*tool.Radius*bag.RadiusFor(slot),
                4f*tool.Strength*bag.StrengthFor(slot));
            var result=World.Mine(edit);
            if (result==DestructibleMountain.StrikeResult.Hit)
            {
                guestStrike=save.Journal.Count;
                Impact?.Invoke(center);
                PartnerSwing?.Invoke();
            }
            if (result==DestructibleMountain.StrikeResult.Full) { Begin(Kind.Full); Send(); }
        }

        internal void WaitForGuest()
        {
            wire.DropPeer();
            havePose=Ready=false;
            deadline=nextPose=nextStrike=0;
        }

        public void Dispose()
        {
            wire.Dispose();
            writer.Dispose();
        }
    }
}
