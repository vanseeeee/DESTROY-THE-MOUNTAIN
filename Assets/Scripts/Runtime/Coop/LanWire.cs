using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace DestroyTheMountain.Coop
{
    // One peer, ordered reliable frames. Poll from the game loop, never wait on I/O.
    internal sealed class LanWire : IDisposable
    {
        internal const int Port = 47776;
        private const int MaxFrame = 10001024;
        private readonly Queue<byte[]> outbound = new Queue<byte[]>();
        private readonly byte[] header = new byte[4];
        private byte[] body;
        private int received, sent, queued;
        private TcpListener listener;
        private TcpClient peer;
        private Task connecting;
        internal bool Connected { get; private set; }
        internal bool Hosting => listener != null;

        internal static bool Local(IPAddress address)
        {
            byte[] b=address.GetAddressBytes();
            return b.Length==4 && (b[0]==127 || b[0]==10 || (b[0]==192 && b[1]==168) ||
                (b[0]==172 && b[1]>=16 && b[1]<=31));
        }

        internal void Listen(bool loopback=false)
        {
            listener=new TcpListener(loopback ? IPAddress.Loopback : IPAddress.Any,Port);
            listener.Start(1);
        }

        internal void Join(string ip)
        {
            if (!IPAddress.TryParse(ip.Trim(),out var address) || !Local(address))
                throw new InvalidDataException("нужен локальный IPv4 хоста");
            peer=new TcpClient(AddressFamily.InterNetwork);
            connecting=peer.ConnectAsync(address,Port);
        }

        internal void Send(ReadOnlySpan<byte> payload)
        {
            if (payload.Length==0 || payload.Length>MaxFrame || queued+payload.Length>MaxFrame+262144 ||
                outbound.Count>=512) throw new IOException("переполнена очередь сети");
            var packet=new byte[payload.Length+4];
            BitConverter.TryWriteBytes(packet.AsSpan(0,4),payload.Length);
            payload.CopyTo(packet.AsSpan(4));
            outbound.Enqueue(packet);
            queued+=packet.Length;
        }

        internal void Tick(Action<byte[]> consume)
        {
            if (!Connected)
            {
                if (Hosting)
                {
                    if (!listener.Pending()) return;
                    peer=listener.AcceptTcpClient();
                    if (!Local(((IPEndPoint)peer.Client.RemoteEndPoint).Address))
                    {
                        peer.Close();
                        peer=null;
                        return;
                    }

                }
                else
                {
                    if (!connecting.IsCompleted) return;
                    connecting.GetAwaiter().GetResult();
                }
                peer.NoDelay=true;
                peer.Client.Blocking=false;
                Connected=true;
            }
            // Keep the host socket bound across retries. A third player cannot
            // queue up and get into the next session after the current peer leaves.
            if (Hosting && listener.Pending()) listener.AcceptTcpClient().Close();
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
                    if (length<=0 || length>(Hosting ? 128 : MaxFrame))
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

        internal void DropPeer()
        {
            peer?.Close();
            peer=null;
            Connected=false;
            outbound.Clear();
            body=null;
            sent=received=queued=0;
        }

        public void Dispose()
        {
            peer?.Close();
            listener?.Stop();
            Connected=false;
        }
    }
}
