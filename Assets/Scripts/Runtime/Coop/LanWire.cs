using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace DestroyTheMountain.Coop
{
    // One peer, ordered reliable frames. Poll from the game loop, never wait on I/O.
    internal interface IPeer : IDisposable
    {
        void Send(ReadOnlySpan<byte> payload);
        void Tick(Action<byte[]> consume);
    }

    internal sealed class LanWire : IPeer
    {
        internal const int Port = 47776;
        internal const int MaxFrame = 10001024;
        private readonly Queue<byte[]> outbound = new Queue<byte[]>();
        private readonly byte[] header = new byte[4];
        private byte[] body;
        private int received, sent, queued;
        private bool accepted;
        private TcpClient peer;
        private Task connecting;
        internal bool Connected { get; private set; }


        internal static bool Local(IPAddress address)
        {
            byte[] b=address.GetAddressBytes();
            return b.Length==4 && (b[0]==127 || b[0]==10 || (b[0]==192 && b[1]==168) ||
                (b[0]==172 && b[1]>=16 && b[1]<=31));
        }

        internal LanWire(TcpClient client=null)
        {
            peer=client;
            accepted=client!=null;
        }

        internal void Join(string ip)
        {
            if (!IPAddress.TryParse(ip.Trim(),out var address) || address.ToString()!=ip.Trim() ||
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                !Local(address))
                throw new InvalidDataException("введи локальный IPv4 хоста");
            peer=new TcpClient(AddressFamily.InterNetwork);
#else
                !(Local(address) || RadminNetwork.IsAddress(address)))
                throw new InvalidDataException("введи IPv4 хоста из LAN или Radmin VPN");
            if (RadminNetwork.IsAddress(address))
            {
                var source=RadminNetwork.RequireAddress();
                if (address.Equals(source)) throw new InvalidDataException("это твой IP · введи IP друга");
                peer=new TcpClient(new IPEndPoint(source,0));
            }
            else peer=new TcpClient(AddressFamily.InterNetwork);
#endif
            connecting=peer.ConnectAsync(address,Port);
        }

        public void Send(ReadOnlySpan<byte> payload)
        {
            if (payload.Length==0 || payload.Length>MaxFrame || queued+payload.Length>MaxFrame+262144 ||
                outbound.Count>=512) throw new IOException("переполнена очередь сети");
            var packet=new byte[payload.Length+4];
            BitConverter.TryWriteBytes(packet.AsSpan(0,4),payload.Length);
            payload.CopyTo(packet.AsSpan(4));
            outbound.Enqueue(packet);
            queued+=packet.Length;
        }

        public void Tick(Action<byte[]> consume)
        {
            if (!Connected)
            {
                if (!accepted)
                {
                    if (!connecting.IsCompleted) return;
                    connecting.GetAwaiter().GetResult();
                }
                peer.NoDelay=true;
                peer.Client.Blocking=false;
                Connected=true;
            }
            var socket=peer.Client;
            for (int n=0;n<64 && outbound.Count>0 && socket.Poll(0,SelectMode.SelectWrite);n++)
            {
                var packet=outbound.Peek();
                int size=socket.Send(packet,sent,packet.Length-sent,SocketFlags.None,out var status);
                if (status==SocketError.WouldBlock) break;
                Check(size,status);
                sent+=size;
                queued-=size;
                if (sent==packet.Length) { outbound.Dequeue(); sent=0; }
            }
            for (int n=0;n<96 && socket.Poll(0,SelectMode.SelectRead);n++)
            {
                var buffer=body ?? header;
                int size=socket.Receive(buffer,received,buffer.Length-received,SocketFlags.None,out var status);
                if (status==SocketError.WouldBlock) break;
                Check(size,status);
                received+=size;
                if (received!=buffer.Length) continue;
                received=0;
                if (body==null)
                {
                    int length=BitConverter.ToInt32(header,0);
                    if (length<=0 || length>(accepted ? 512 : MaxFrame))
                        throw new InvalidDataException("неверная длина пакета");
                    body=new byte[length];
                }
                else
                {
                    body=null;
                    consume(buffer);
                }
            }
        }

        private static void Check(int size,SocketError status)
        {
            if (size<=0 || status!=SocketError.Success) throw new IOException("соединение закрыто");
        }

        public void Dispose() => peer?.Close();
    }
}
