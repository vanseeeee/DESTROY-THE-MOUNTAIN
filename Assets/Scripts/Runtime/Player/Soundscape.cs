using DestroyTheMountain.Mountain;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    // One local mix. No music, probes or audio samples travel over the network.
    internal sealed class Soundscape
    {
        private readonly GameObject root=new GameObject("Valley soundscape");
        private readonly AudioSource meadow,dusk,hollow,geode,score;
        private readonly PrototypePickaxe tools;
        private float nextProbe, enclosure, resonance, targetCave, targetGeode;
        internal float Ambience=Mathf.Clamp01(PlayerPrefs.GetFloat("dtm.ambience",.7f));
        internal float Music=Mathf.Clamp01(PlayerPrefs.GetFloat("dtm.music",.42f));
        internal bool Inside => enclosure>.48f;

        internal Soundscape(PrototypePickaxe pickaxe)
        {
            tools=pickaxe;
            meadow=Loop("Meadow");
            dusk=Loop("Dusk");
            hollow=Loop("Hollow");
            geode=Loop("Geode");
            score=Loop("Ridgeline");
        }

        private AudioSource Loop(string name)
        {
            var source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=true;
            source.volume=0;
            source.clip=Resources.Load<AudioClip>("Audio/"+name);
            if (source.clip) source.Play();
            return source;
        }

        private static bool Rock(Vector3 point,Vector3 direction,DestructibleMountain world) =>
            Physics.Raycast(point,direction,out var hit,48) &&
            hit.collider.GetComponentInParent<DestructibleMountain>()==world;

        private void Probe(Vector3 eye,DestructibleMountain world)
        {
            targetCave=targetGeode=0;
            if (!world || !Rock(eye,Vector3.up,world)) return;
            // Under a ledge the valley remains audible through the open sides.
            int walls=0;
            if (Rock(eye,Vector3.right,world)) walls++;
            if (Rock(eye,Vector3.left,world)) walls++;
            if (Rock(eye,Vector3.forward,world)) walls++;
            if (Rock(eye,Vector3.back,world)) walls++;
            targetCave=Mathf.Clamp01(.24f+walls*.25f);
            var local=world.transform.InverseTransformPoint(eye);
            targetGeode=targetCave*RockField.GeodeResonance(local);
        }

        internal void Tick(Vector3 eye,DestructibleMountain world,bool playing)
        {
            if (playing && Time.unscaledTime>=nextProbe)
            {
                nextProbe=Time.unscaledTime+.25f;
                Probe(eye,world);
            }
            float blend=1-Mathf.Exp(-2.2f*Time.unscaledDeltaTime);
            enclosure=Mathf.Lerp(enclosure,targetCave,blend);
            resonance=Mathf.Lerp(resonance,targetGeode,blend);
            float outside=(1-enclosure)*Ambience*(playing ? .29f : .16f);
            meadow.volume=outside*(1-ValleyClock.Night);
            dusk.volume=outside*ValleyClock.Night;
            hollow.volume=Ambience*enclosure*.30f;
            geode.volume=Ambience*resonance*.34f;
            score.volume=Music*(.42f-.16f*enclosure-.10f*resonance);
            if (tools) tools.CaveEcho(enclosure);
        }

        // Audition only the two mix controls while the rest of the game is paused.
        internal void Preview(bool enabled)
        {
            meadow.ignoreListenerPause=dusk.ignoreListenerPause=enabled;
            hollow.ignoreListenerPause=geode.ignoreListenerPause=enabled;
            score.ignoreListenerPause=enabled;
        }

        internal void Dispose() => Object.Destroy(root);
    }
}
