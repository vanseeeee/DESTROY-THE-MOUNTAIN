using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using DestroyTheMountain.Mountain;
using DestroyTheMountain.Player;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    internal sealed class MinerPose
    {
        internal Vector3 Position;
        internal float Yaw, Pitch;
        internal int Slot;
        internal byte Outfit;
        internal bool Visible, Flying, Cutting;
        internal int Module;
    }

    // Slot zero is the host. A client only talks to zero, never to the other guests.
    internal sealed partial class LanSession : IDisposable
    {
        private const int Version=0x44544d0a;
        internal const int Limit=4, VoiceSamples=320;
        private enum Kind : byte { Hello, World, Pose, Request, Dig, Inventory, Sell, Full, Voice, Seat, Pulse, Flash, Bore, Busy }
        private sealed class Peer
        {
            internal IPeer Wire;
            internal bool Ready;
            internal int Sequence, Revision;
            internal float Deadline, NextStrike, VoiceTime;
            internal Action<byte[]> Receive;
        }

        private readonly Peer[] peers=new Peer[Limit];
        internal readonly MinerPose[] Players={new MinerPose(),new MinerPose(),new MinerPose(),new MinerPose()};
        internal byte Outfit;
        private TcpListener listener;
        private IPAddress vpnAddress;
        private readonly MountainSave save;
        private readonly Vector3 station;
        private readonly MemoryStream output=new MemoryStream();
        private readonly BinaryWriter writer;
        private DestructibleMountain World => save.World;
        private int pin;
        private float clock,nextPose;
        internal bool Hosting => listener!=null;
        internal bool JoinedFinished { get; private set; }
        internal int ConfirmedVolume { get; private set; }
        internal int LocalId { get; private set; }
        internal int Count
        {
            get
            {
                int n=1;
                for (int i=0;i<Limit;i++)
                    if (i!=LocalId && (Hosting ? peers[i]?.Ready==true : Players[i].Visible)) n++;
                return n;
            }
        }
        internal bool Ready => Hosting ? Count>1 : peers[0]?.Ready==true;
        internal Action<Vector3> Impact;
        internal Action<int> Swing;
        internal Action Full;
        internal Action<int,byte[]> Voice;
        internal Action<string> Notice;

        internal LanSession(MountainSave owner,Vector3 counter)
        {
            save=owner;
            station=counter;
            writer=new BinaryWriter(output);
        }

        internal IPAddress VpnAddress => vpnAddress;

        internal void Listen(int code,bool loopback=false,bool radmin=false)
        {
            pin=code;
            vpnAddress=radmin ? RadminNetwork.RequireAddress() : null;
            listener=new TcpListener(vpnAddress ?? (loopback ? IPAddress.Loopback : IPAddress.Any),LanWire.Port);
            listener.Start(Limit);
        }

        private void Attach(int id,IPeer wire)
        {
            peers[id]=new Peer { Wire=wire, Receive=data=>Receive(id,data) };
        }

        internal bool Accept(IPeer wire)
        {
            if (Hosting)
                for (int id=1;id<Limit;id++)
                    if (peers[id]==null) { Attach(id,wire); return true; }
            wire.Dispose();
            return false;
        }

        internal void Join(string ip,int code)
        {
            var wire=new LanWire();
            try { wire.Join(ip); Join(wire,code); }
            catch { wire.Dispose(); throw; }
        }

        internal void Join(IPeer wire,int code)
        {
            Attach(0,wire);
            Begin(Kind.Hello);
            writer.Write(Version);
            writer.Write(code);
            Send(0);
        }

        private void Begin(Kind type)
        {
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
        private static bool NetworkError(Exception e) => e is IOException || e is InvalidDataException ||
            e is SocketException || e is ArgumentException || e is OverflowException;

        private void Drop(int id)
        {
            bool joined=peers[id].Ready;
            peers[id].Wire.Dispose();
            peers[id]=null;
            Players[id].Visible=false;
            if (Driver==id) Driver=-1;
            Notice?.Invoke(joined ? $"Игрок {id+1} вышел" : "Подключение отклонено");
        }

        private void Send(int id)
        {
            if (peers[id]==null) return;
            try { peers[id].Wire.Send(output.GetBuffer().AsSpan(0,(int)output.Length)); }
            catch (Exception e) when (Hosting && NetworkError(e)) { Drop(id); }
        }

        private void Broadcast(int except=-1)
        {
            for (int i=1;i<Limit;i++)
                if (i!=except && peers[i]?.Ready==true) Send(i);
        }

        internal void Tick(float now,Vector3 feet,float yaw,float pitch,int slot)
        {
            clock=now;
            // Inventory packets may arrive during Tick. Keep the driver's latest
            // locally simulated pose instead of echoing a stale host position.
            var localRig=World.Inventory;
            if (Hosting && listener.Pending())
            {
                var socket=listener.AcceptTcpClient();
                var local=((IPEndPoint)socket.Client.LocalEndPoint).Address;
                var remote=((IPEndPoint)socket.Client.RemoteEndPoint).Address;
                if (RadminNetwork.Allows(vpnAddress,local,remote)) Accept(new LanWire(socket));
                else socket.Close();
            }
            for (int i=0;i<Limit;i++)
            {
                var peer=peers[i];
                if (peer==null) continue;
                try
                {
                    if (peer.Deadline==0) peer.Deadline=now+15;
                    peer.Wire.Tick(peer.Receive);
                    if (now>peer.Deadline) throw new IOException("истекло время подключения");
                }
                catch (Exception e) when (Hosting && NetworkError(e))
                {
                    if (peers[i]!=null) Drop(i);
                }
            }
            if (!Ready) return;
            if (Hosting) SyncWorld(0);
            if (now<nextPose) return;
            nextPose=now+.05f;
            Begin(Kind.Pose);
            WritePose(feet,yaw,pitch,slot,Flying,Module,Cutting,Outfit);
            if (!Hosting)
            {
                bool driving=Driver==LocalId && localRig.Parked && !SeatGranted;
                writer.Write(driving);
                if (driving) { WritePoint(localRig.ParkingPoint); writer.Write(localRig.ParkingYaw); }
                Send(0);
                return;
            }
            writer.Write((byte)(Driver+1));
            for (int id=1;id<Limit;id++)
            {
                var p=Players[id];
                writer.Write(p.Visible);
                if (p.Visible) WritePose(p.Position,p.Yaw,p.Pitch,p.Slot,p.Flying,p.Module,p.Cutting,p.Outfit);
            }
            Broadcast();
        }

        private void WritePose(Vector3 feet,float yaw,float pitch,int slot,bool flying,int module,bool cutting,byte outfit)
        {
            WritePoint(feet);
            writer.Write(yaw);
            writer.Write(pitch);
            writer.Write((byte)slot);
            writer.Write(flying);
            writer.Write((byte)module);
            writer.Write(cutting);
            writer.Write(outfit);
        }

        private void ReadPose(BinaryReader r,int id)
        {
            var pos=Point(r);
            float yaw=r.ReadSingle(), pitch=r.ReadSingle();
            int tool=r.ReadByte();
            if (!(Mathf.Abs(pos.x)<=1000 && Mathf.Abs(pos.z)<=1000 && pos.y>=-100 && pos.y<=800 &&
                Mathf.Abs(yaw)<=361 && Mathf.Abs(pitch)<=361 && tool<MiningState.ToolCount))
                throw new InvalidDataException("неверная позиция");
            var p=Players[id];
            p.Position=pos;
            p.Yaw=yaw;
            p.Pitch=pitch;
            p.Slot=tool<World.Inventory.OwnedTools ? tool : 0;
            p.Flying=r.ReadBoolean() && World.Inventory.SkiffReady;
            p.Module=r.ReadByte();
            p.Cutting=r.ReadBoolean();
            p.Outfit=r.ReadByte();
            if (p.Outfit>=Player.Workwear.Names.Length) throw new InvalidDataException("Неверная экипировка");
            if (p.Module>2) throw new InvalidDataException("Неверный модуль");
            p.Visible=id!=LocalId;
        }

        // Drain host edits before a guest strike so only that strike carries its ID.
        private void SyncWorld(int author)
        {
            for (int id=1;id<Limit;id++)
            {
                var peer=peers[id];
                if (peer==null || !peer.Ready) continue;
                while (peer.Sequence<save.Journal.Count && peers[id]!=null)
                {
                    var edit=save.Journal[peer.Sequence++];
                    Begin(Kind.Dig);
                    writer.Write(peer.Sequence);
                    writer.Write((byte)author);
                    WritePoint(edit.Center);
                    writer.Write(edit.Radius);
                    writer.Write(edit.Strength);
                    Send(id);
                }
                if (peer.Revision==World.Inventory.Revision) continue;
                Begin(Kind.Inventory);
                writer.Write(World.RemovedSamples);
                World.Inventory.Write(writer);
                Send(id);
                peer.Revision=World.Inventory.Revision;
            }
        }

        internal void Request(Vector3 center,int slot)
        {
            Begin(Kind.Request);
            WritePoint(center);
            writer.Write((byte)slot);
            Send(0);
        }

        internal void Sell()
        {
            Begin(Kind.Sell);
            Send(0);
        }

        internal void Speak(byte[] samples)
        {
            if (!Ready || samples.Length!=VoiceSamples) return;
            Begin(Kind.Voice);
            if (Hosting) writer.Write((byte)0);
            writer.Write(samples);
            if (Hosting) Broadcast(); else Send(0);
        }

        private void Receive(int id,byte[] data)
        {
            var peer=peers[id];
            if (peer==null) return;
            peer.Deadline=clock+30;
            using var r=new BinaryReader(new MemoryStream(data));
            Kind type=(Kind)r.ReadByte();
            if (!peer.Ready)
            {
                if (Hosting)
                {
                    if (type!=Kind.Hello || r.ReadInt32()!=Version || r.ReadInt32()!=pin)
                        throw new InvalidDataException("неверный код или версия игры");
                    if (World.RemovedSamples<World.InitialSamples) World.Inventory.NewGuest(id);
                    peer.Sequence=save.Journal.Count;
                    peer.Revision=World.Inventory.Revision;
                    var snapshot=DigJournal.Encode(World.Seed,save.Journal,World.Inventory);
                    var frame=new byte[2+snapshot.Length];
                    frame[0]=(byte)Kind.World;
                    frame[1]=(byte)id;
                    snapshot.CopyTo(frame,2);
                    peer.Wire.Send(frame);
                }
                else
                {
                    if (type!=Kind.World) throw new InvalidDataException("ожидался мир хоста");
                    LocalId=r.ReadByte();
                    if (LocalId<1 || LocalId>=Limit) throw new InvalidDataException("неверный номер игрока");
                    var history=DigJournal.Decode(r.ReadBytes(data.Length-2),World.Seed,out var inventory);
                    peer.Sequence=history.Count;
                    save.Visit(history,inventory);
                    JoinedFinished=World.InitialSamples>0 && World.RemovedSamples>=World.InitialSamples;
                    ConfirmedVolume=World.RemovedSamples;
                }
                peer.Ready=true;
                return;
            }
            switch (type)
            {
                case Kind.Pose:
                    ReadPose(r,id);
                    if (Hosting)
                    {
                        if (r.ReadBoolean()) ReadRig(r,id);
                        if (Driver==id) Players[id].Flying=false;
                    }
                    else
                    {
                        Driver=r.ReadByte()-1;
                        if (Driver>=Limit) throw new InvalidDataException("Неверный водитель");
                        for (int i=1;i<Limit;i++)
                            if (r.ReadBoolean()) ReadPose(r,i);
                            else Players[i].Visible=false;
                    }
                    break;
                case Kind.Seat:
                    if (Hosting) Claim(id,r.ReadBoolean());
                    else if (r.ReadBoolean()) { SeatGranted=true; Driver=LocalId; }
                    else Notice?.Invoke("Буровая занята или слишком далеко");
                    break;
                case Kind.Pulse when Hosting:
                    PulseRemote(id,r.ReadByte(),Point(r),Point(r));
                    break;
                case Kind.Bore when Hosting:
                    LaunchRemote(id,Point(r),Point(r));
                    break;
                case Kind.Busy when !Hosting:
                    Notice?.Invoke("Оба автобура заняты");
                    break;
                case Kind.Flash when !Hosting:
                    Beam?.Invoke(Point(r),Point(r),r.ReadBoolean());
                    break;
                case Kind.Voice:
                    int speaker=Hosting ? id : r.ReadByte();
                    if (speaker>=Limit || data.Length!=(Hosting ? 1 : 2)+VoiceSamples)
                        throw new InvalidDataException("неверный пакет голоса");
                    if (!Players[speaker].Visible) break;
                    if (Hosting)
                    {
                        if (peer.VoiceTime>clock+.12f) break;
                        peer.VoiceTime=Mathf.Max(clock,peer.VoiceTime)+.02f;
                        Begin(Kind.Voice);
                        writer.Write((byte)id);
                        writer.Write(data,1,VoiceSamples);
                        Broadcast(id);
                    }
                    Voice?.Invoke(speaker,r.ReadBytes(VoiceSamples));
                    break;
                case Kind.Request when Hosting:
                    Strike(id,Point(r),r.ReadByte());
                    break;
                case Kind.Sell when Hosting:
                    if (Players[id].Visible && Vector3.Distance(Players[id].Position,station)<=6)
                        World.Inventory.Sell(World.Balance);
                    break;
                case Kind.Dig when !Hosting:
                    if (r.ReadInt32()!=++peer.Sequence) throw new InvalidDataException("пропущен удар");
                    int author=r.ReadByte();
                    if (author>=Limit) throw new InvalidDataException("неверный номер игрока");
                    var center=Point(r);
                    float radius=r.ReadSingle(),strength=r.ReadSingle();
                    DigJournal.Validate(center,radius,strength);
                    World.Replicate(new DigCommand(center,radius,strength));
                    Impact?.Invoke(World.transform.TransformPoint(center));
                    if (author!=LocalId) Swing?.Invoke(author);
                    break;
                case Kind.Inventory when !Hosting:
                    if (r.ReadInt32()!=World.RemovedSamples) throw new InvalidDataException("различается объём горы");
                    World.SetReplicaInventory(MiningState.Read(r,MiningState.SaveBytes));
                    ConfirmedVolume=World.RemovedSamples;
                    break;
                case Kind.Full when !Hosting:
                    Full?.Invoke();
                    break;
                default: throw new InvalidDataException("неверная команда сети");
            }
        }

        private void Strike(int id,Vector3 center,int slot)
        {
            var bag=World.Inventory;
            var peer=peers[id];
            if (id==Driver || Players[id].Flying || !Players[id].Visible || slot>=bag.OwnedTools || clock<peer.NextStrike) return;
            var tool=new ToolCycle((HandTool)slot);
            var eye=Players[id].Position+Vector3.up*1.6f;
            float reach=tool.Reach+bag.ReachBonus+tool.Advance+2;
            float distance=Vector3.Distance(eye,center);
            if (!(distance<=reach || (distance<=reach+OreCrystals.MaxExtent && World.IsGeodeTarget(center)))) return;
            peer.NextStrike=clock+tool.BasePeriod/bag.SpeedFor(slot)*.88f;
            SyncWorld(0);
            var result=World.Mine(new DigCommand(center,3.2f*tool.Radius*bag.RadiusFor(slot),
                4f*tool.Strength*bag.StrengthFor(slot)),id);
            if (result==DestructibleMountain.StrikeResult.Hit)
            {
                SyncWorld(id);
                Impact?.Invoke(center);
                Swing?.Invoke(id);
            }
            if (result==DestructibleMountain.StrikeResult.Full) { Begin(Kind.Full); Send(id); }
        }

        public void Dispose()
        {
            listener?.Stop();
            foreach (var peer in peers) peer?.Wire.Dispose();
            writer.Dispose();
        }
    }
}
