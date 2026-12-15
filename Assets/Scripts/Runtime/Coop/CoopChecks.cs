#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Coop
{
    internal static class CoopChecks
    {
        [MenuItem("Tools/Destroy the Mountain/Test voice and Steam invites")]
        internal static void Verify()
        {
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
