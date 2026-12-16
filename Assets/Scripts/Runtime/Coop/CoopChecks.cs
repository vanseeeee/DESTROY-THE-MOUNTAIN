#if UNITY_EDITOR
using System;
using System.Net;
using System.Net.NetworkInformation;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    internal static class CoopChecks
    {
        [MenuItem("Tools/Destroy the Mountain/Test voice and Steam invites")]
        internal static void Verify()
        {
            var vpn=IPAddress.Parse("26.3.4.5");
            var guest=IPAddress.Parse("26.17.8.9");
            var lan=IPAddress.Parse("192.168.1.10");
            if (!RadminNetwork.Matches("Ethernet","Famatech Radmin VPN Ethernet Adapter",OperationalStatus.Up,vpn) ||
                !RadminNetwork.Matches("Radmin VPN","Virtual",OperationalStatus.Up,vpn) ||
                RadminNetwork.Matches("Ethernet","Virtual",OperationalStatus.Up,vpn) ||
                RadminNetwork.Matches("Radmin VPN","Virtual",OperationalStatus.Down,vpn) ||
                RadminNetwork.Matches("Radmin VPN","Virtual",OperationalStatus.Up,lan) ||
                !RadminNetwork.Allows(vpn,vpn,guest) || RadminNetwork.Allows(vpn,lan,guest) ||
                RadminNetwork.Allows(vpn,vpn,lan) || RadminNetwork.Allows(null,vpn,guest) ||
                RadminNetwork.Allows(null,lan,guest) || !RadminNetwork.Allows(null,lan,lan) ||
                RadminNetwork.Allows(vpn,vpn,IPAddress.IPv6Loopback))
                throw new Exception("Radmin adapter or peer isolation failed.");
            Debug.Log("PASS Radmin adapter detection and VPN/LAN isolation.");

            var mic=new ProximityVoice();
            if (!mic.Gate(0)) throw new Exception("PTT must bypass voice detection.");
            mic.Automatic=true;
            if (mic.Gate(.001f) || !mic.Gate(1f) || !mic.Gate(0))
                throw new Exception("Voice threshold or hold failed.");
            for (int i=0;i<15;i++) mic.Gate(0);
            if (mic.Gate(0)) throw new Exception("Silence did not close the gate.");
            mic.Threshold=.12f;
            if (mic.Gate(1f)) throw new Exception("Voice sensitivity ignored.");
            mic.Gate(12);
            mic.Stop();
            if (mic.Gate(0)) throw new Exception("Focus loss retained the voice gate.");

            const ulong host=76561198000000001;
            string invite=SteamInvite.Format(host,345678);
            foreach (string command in new[]{invite,"Game.exe  \""+invite+"\"","  "+invite+"   -windowed"})
                if (!SteamInvite.TryRead(command,out var id,out var code) || id!=host || code!=345678)
                    throw new Exception("Steam invite did not round-trip.");
            foreach (string bad in new[]{null,"","+dtm_join 0 345678","+dtm_join 123 -12345",
                "+dtm_join 100 12345",invite+" "+invite,"+dtm_join 123 000000"})
                if (SteamInvite.TryRead(bad,out _,out _)) throw new Exception("Invalid invite accepted.");
            Debug.Log("PASS voice gate, silence, focus reset, Steam launch and overlay strings.");
        }
    }
}
#endif
