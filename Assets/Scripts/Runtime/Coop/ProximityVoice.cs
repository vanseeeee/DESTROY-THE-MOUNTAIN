using UnityEngine;

namespace DestroyTheMountain.Coop
{
    // Mono signed 8-bit PCM, 20 ms per frame. Capture only in focused gameplay, with PTT or explicit opt-in.
    internal sealed class ProximityVoice
    {
        internal const int Rate=16000;
        private const int Frame=LanSession.VoiceSamples;
        private readonly byte[] encoded=new byte[Frame];
        private readonly float[] samples=new float[Frame];
        private AudioClip mic;
        private int read;
        private bool failed;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private AsyncOperation permission;
#endif
        internal bool Automatic;
        internal string Device;
        internal float Threshold=.027f, Volume=1;
        private int hangover;
        private string current;
        internal bool Transmitting { get; private set; }

        internal bool Gate(float energy)
        {
            if (!Automatic) return true;
            if (energy>=Frame*Threshold*Threshold) hangover=13;
            if (hangover==0) return false;
            hangover--;
            return true;
        }

        internal void Capture(LanSession link,bool active)
        {
            if (!active) { Stop(); failed=false; return; }
            if (failed) return;
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                permission ??= Application.RequestUserAuthorization(UserAuthorization.Microphone);
                if (!permission.isDone) return;
                throw new System.InvalidOperationException("Нет доступа к микрофону");
            }
#endif
            if (!mic)
            {
                current=string.IsNullOrEmpty(Device) ? null : Device;
                var devices=Microphone.devices;
                if (devices.Length!=0 && (current==null || System.Array.IndexOf(devices,current)>=0))
                    mic=Microphone.Start(current,true,1,Rate);
                if (!mic || mic.channels!=1)
                    throw new System.InvalidOperationException("Микрофон недоступен");
                read=0;
            }
            int end=Microphone.GetPosition(current);
            if (end<0) throw new System.InvalidOperationException("Микрофон отключён");
            int available=(end-read+mic.samples)%mic.samples;
            if (available>Frame*5) read=(end+mic.samples-Frame*2)%mic.samples;
            while ((end-read+mic.samples)%mic.samples>=Frame)
            {
                if (!mic.GetData(samples,read)) break;
                float energy=0;
                for (int i=0;i<Frame;i++) energy+=samples[i]*samples[i];
                read=(read+Frame)%mic.samples;
                Transmitting=Gate(energy);
                if (!Transmitting) continue;
                for (int i=0;i<Frame;i++)
                    encoded[i]=(byte)(128+Mathf.RoundToInt(Mathf.Clamp(samples[i],-1,1)*127));
                link.Speak(encoded);
            }
        }

        internal void Fail() { failed=true; Stop(); }

        internal void Stop()
        {
            Transmitting=false;
            hangover=0;
            if (!mic) return;
            Microphone.End(current);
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
        private readonly AudioLowPassFilter low;
        private readonly AudioEchoFilter echo;
        private float nextProbe;

        internal void Mix(Vector3 listener,Vector3 mouth,float volume,bool cave)
        {
            source.volume=volume;
            if (Time.unscaledTime<nextProbe) return;
            nextProbe=Time.unscaledTime+.15f;
            bool blocked=Physics.Linecast(listener,mouth,out var hit) &&
                hit.collider.GetComponentInParent<Mountain.DestructibleMountain>();
            low.cutoffFrequency=blocked ? 1050 : 21000;
            low.enabled=blocked;
            echo.enabled=cave;
        }

        internal VoiceSpeaker(GameObject head)
        {
            source=head.AddComponent<AudioSource>();
            source.playOnAwake=false;
            low=head.AddComponent<AudioLowPassFilter>();
            low.enabled=false;
            echo=head.AddComponent<AudioEchoFilter>();
            echo.delay=118;
            echo.decayRatio=.28f;
            echo.wetMix=.22f;
            echo.dryMix=1;
            echo.enabled=false;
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
