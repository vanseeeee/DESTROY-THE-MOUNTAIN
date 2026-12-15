#if DTM_STEAM && UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Steamworks;

namespace DestroyTheMountain.Coop
{
    // Optional Steamworks.NET build. Only exchange Steam identities, never LAN addresses.
    internal sealed class SteamBridge : IDisposable
    {
        private const int Channel=47776;
        private readonly Dictionary<ulong,SteamPeer> peers=new Dictionary<ulong,SteamPeer>();
        private readonly IntPtr[] messages=new IntPtr[32];
        private Callback<GameRichPresenceJoinRequested_t> invite;
        private Callback<SteamNetworkingMessagesSessionRequest_t> request;
        private LanSession host;
        private ulong invitedBy;
        internal int Code { get; private set; }
        internal bool Invited => invitedBy!=0;
        internal bool Available { get; private set; }

        internal void Start()
        {
            if (!SteamAPI.Init()) return;
            Available=true;
            SteamNetworkingUtils.InitRelayNetworkAccess();
            invite=Callback<GameRichPresenceJoinRequested_t>.Create(e=>Parse(e.m_rgchConnect));
            request=Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnRequest);
            SteamApps.GetLaunchCommandLine(out var command,1024);
            Parse(command);
            if (!Invited) Parse(Environment.CommandLine);
        }

        private static bool Friend(ulong id) => id!=0 &&
            SteamFriends.GetFriendRelationship(new CSteamID(id))==EFriendRelationship.k_EFriendRelationshipFriend;

        private void Parse(string command)
        {
            if (string.IsNullOrEmpty(command)) return;
            var parts=command.Split(' ');
            int i=Array.IndexOf(parts,"+dtm_join");
            if (i<0 || i+2>=parts.Length || !ulong.TryParse(parts[i+1],out var id) ||
                !int.TryParse(parts[i+2],out int code) || code<100000 || code>999999 || !Friend(id)) return;
            invitedBy=id;
            Code=code;
        }

        internal void Decline() => invitedBy=0;

        internal void Invite(int pin) => SteamFriends.ActivateGameOverlayInviteDialogConnectString(
            $"+dtm_join {SteamUser.GetSteamID().m_SteamID} {pin}");

        private void OnRequest(SteamNetworkingMessagesSessionRequest_t e)
        {
            var identity=e.m_identityRemote;
            ulong id=identity.GetSteamID64();
            if (host==null || !Friend(id) || peers.ContainsKey(id)) return;
            if (SteamNetworkingMessages.AcceptSessionWithUser(ref identity)) host.Accept(Create(id,true));
        }

        private SteamPeer Create(ulong id,bool incoming=false)
        {
            var peer=new SteamPeer(id,incoming,()=>peers.Remove(id));
            peers.Add(id,peer);
            return peer;
        }

        internal IPeer Connect()
        {
            ulong id=invitedBy;
            invitedBy=0;
            if (!Friend(id)) throw new IOException("Друг недоступен");
            return Create(id);
        }

        internal void Tick(LanSession link)
        {
            if (!Available) return;
            host=link!=null && link.Hosting ? link : null;
            SteamAPI.RunCallbacks();
            int count=SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel,messages,messages.Length);
            for (int i=0;i<count;i++)
            {
                try
                {
                    var m=SteamNetworkingMessage_t.FromIntPtr(messages[i]);
                    if (peers.TryGetValue(m.m_identityPeer.GetSteamID64(),out var peer))
                        peer.Enqueue(m.m_pData,m.m_cbSize);
                }
                finally { SteamNetworkingMessage_t.Release(messages[i]); }
            }
        }

        public void Dispose()
        {
            if (!Available) return;
            request?.Dispose();
            invite?.Dispose();
            SteamAPI.Shutdown();
            Available=false;
        }

        // Ordered Steam messages carry fragments of a single length-prefixed frame.
        // Throttle large snapshots so they fit the Steam send buffer.
        private sealed class SteamPeer : IPeer
        {
            private const int Block=32768;
            private readonly Queue<byte[]> sends=new Queue<byte[]>(), receives=new Queue<byte[]>();
            private readonly Action detach;
            private readonly int maxReceive;
            private SteamNetworkingIdentity remote;
            private int queued,offset,received;
            private byte[] frame;
            private bool closed,broken;

            internal SteamPeer(ulong id,bool incoming,Action onClose)
            {
                maxReceive=incoming ? 512 : LanWire.MaxFrame;
                remote.SetSteamID64(id);
                detach=onClose;
            }

            public void Send(ReadOnlySpan<byte> payload)
            {
                if (payload.Length==0 || payload.Length>LanWire.MaxFrame ||
                    queued+payload.Length>LanWire.MaxFrame+262144 || sends.Count>=512)
                    throw new IOException("переполнена очередь Steam");
                byte[] data=new byte[payload.Length+4];
                BitConverter.TryWriteBytes(data.AsSpan(),payload.Length);
                payload.CopyTo(data.AsSpan(4));
                sends.Enqueue(data);
                queued+=data.Length;
            }

            internal void Enqueue(IntPtr data,int n)
            {
                if (broken || n<=0 || n>Block || receives.Count>=64) { broken=true; return; }
                if (frame==null)
                {
                    if (n<5) { broken=true; return; }
                    int length=Marshal.ReadInt32(data);
                    if (length<1 || length>maxReceive) { broken=true; return; }
                    frame=new byte[length];
                    received=0;
                    n-=4;
                    data+=4;
                }
                if (n>frame.Length-received) { broken=true; return; }
                Marshal.Copy(data,frame,received,n);
                received+=n;
                if (received==frame.Length) { receives.Enqueue(frame); frame=null; }
            }

            public void Tick(Action<byte[]> consume)
            {
                if (broken) throw new IOException("ошибка пакета Steam");
                for (int i=0;i<16 && sends.Count>0;i++)
                {
                    var data=sends.Peek();
                    int size=Math.Min(Block,data.Length-offset);
                    var handle=GCHandle.Alloc(data,GCHandleType.Pinned);
                    EResult result;
                    try
                    {
                        result=SteamNetworkingMessages.SendMessageToUser(ref remote,
                            handle.AddrOfPinnedObject()+offset,(uint)size,Constants.k_nSteamNetworkingSend_Reliable,Channel);
                    }
                    finally { handle.Free(); }
                    if (result==EResult.k_EResultLimitExceeded) break;
                    if (result!=EResult.k_EResultOK) throw new IOException("ошибка соединения Steam");
                    offset+=size;
                    queued-=size;
                    if (offset==data.Length) { sends.Dequeue(); offset=0; }
                }
                while (!closed && receives.Count>0) consume(receives.Dequeue());
            }

            public void Dispose()
            {
                if (closed) return;
                closed=true;
                SteamNetworkingMessages.CloseChannelWithUser(ref remote,Channel);
                detach();
            }
        }
    }
}
#endif
