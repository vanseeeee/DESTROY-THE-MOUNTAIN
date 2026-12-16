using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DestroyTheMountain.Coop
{
    // 26/8 is public address space. Only use it through a live Radmin adapter.
    internal static class RadminNetwork
    {
        internal static bool IsAddress(IPAddress ip) =>
            ip.AddressFamily==AddressFamily.InterNetwork && ip.GetAddressBytes()[0]==26;

        internal static bool Matches(string name,string description,OperationalStatus status,IPAddress ip) =>
            status==OperationalStatus.Up && IsAddress(ip) &&
            (name.IndexOf("Radmin VPN",StringComparison.OrdinalIgnoreCase)>=0 ||
             description.IndexOf("Radmin VPN",StringComparison.OrdinalIgnoreCase)>=0 ||
             description.IndexOf("Famatech Radmin",StringComparison.OrdinalIgnoreCase)>=0);

        internal static IPAddress RequireAddress()
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus!=OperationalStatus.Up) continue;
                foreach (var item in adapter.GetIPProperties().UnicastAddresses)
                    if (Matches(adapter.Name,adapter.Description,adapter.OperationalStatus,item.Address))
                        return item.Address;
            }
            throw new InvalidDataException("включи Radmin VPN и войди в сеть друзей");
        }

        internal static bool Allows(IPAddress vpn,IPAddress local,IPAddress remote) =>
            vpn==null ? LanWire.Local(local) && LanWire.Local(remote) :
            vpn.Equals(local) && IsAddress(vpn) && IsAddress(remote) && !remote.Equals(vpn);
    }
}
