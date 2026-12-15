using UnityEngine;

namespace DestroyTheMountain.Coop
{
    // Mono signed 8-bit PCM, 20 ms per frame. Capture only while PTT is held.
    internal sealed class ProximityVoice
    {
        internal const int Rate=16000;
        private const int Frame=LanSession.VoiceSamples;
        private readonly byte[] encoded=new byte[Frame];
        private readonly float[] samples=new float[Frame];
        private AudioClip mic;
        private int read;
        private bool failed;
        internal bool Transmitting => mic && Microphone.IsRecording(null);

        internal void Capture(LanSession link,bool held)
        {
            if (!held) { Stop(); failed=false; return; }
            if (failed) return;
            if (!mic)
            {
                if (Microphone.devices.Length!=0) mic=Microphone.Start(null,true,1,Rate);
                if (!mic || mic.channels!=1)
                    throw new System.InvalidOperationException("Микрофон недоступен");
                read=0;
            }
            int end=Microphone.GetPosition(null);
            if (end<0) return;
            int available=(end-read+mic.samples)%mic.samples;
            if (available>Frame*5) read=(end+mic.samples-Frame*2)%mic.samples;
            while ((end-read+mic.samples)%mic.samples>=Frame)
            {
                if (!mic.GetData(samples,read)) break;
                for (int i=0;i<Frame;i++)
                    encoded[i]=(byte)(128+Mathf.RoundToInt(Mathf.Clamp(samples[i],-1,1)*127));
                link.Speak(encoded);
                read=(read+Frame)%mic.samples;
            }
        }

        internal void Fail() { failed=true; Stop(); }

        internal void Stop()
        {
            if (!mic) return;
            Microphone.End(null);
            Object.Destroy(mic);
            mic=null;
        }
    }

    // Audio thread pulls from a bounded FIFO. Never touch Unity objects in Read.
    internal sealed class VoiceSpeaker
    {
        private const int Frame=LanSession.VoiceSamples;
        private readonly float[] ring=new float[Frame*10];
        private int start,count;
        private bool buffering=true;
        private readonly AudioSource source;
        private readonly AudioClip clip;

        internal VoiceSpeaker(GameObject head)
        {
            source=head.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=1;
            source.dopplerLevel=0;
            source.minDistance=2;
            source.maxDistance=32;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.loop=true;
            clip=AudioClip.Create("Miner voice",ProximityVoice.Rate,1,ProximityVoice.Rate,true,Read);
            source.clip=clip;
            source.Play();
        }

        internal void Push(byte[] packet)
        {
            if (!source.isPlaying && source.gameObject.activeInHierarchy) source.Play();
            lock (ring)
            {
                if (count+Frame>ring.Length)
                {
                    start=(start+count-Frame)%ring.Length;
                    count=Frame;
                }
                foreach (byte value in packet)
                {
                    ring[(start+count)%ring.Length]=(value-128)/128f;
                    count++;
                }
            }
        }

        private void Read(float[] data)
        {
            lock (ring)
            {
                int n=buffering && count<2*Frame ? 0 : System.Math.Min(count,data.Length);
                for (int i=0;i<n;i++) data[i]=ring[(start+i)%ring.Length];
                System.Array.Clear(data,n,data.Length-n);
                start=(start+n)%ring.Length;
                count-=n;
                buffering=n<data.Length;
            }
        }

        internal void Destroy()
        {
            source.Stop();
            Object.Destroy(clip);
        }
    }
}
