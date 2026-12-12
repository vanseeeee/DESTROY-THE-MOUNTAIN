using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Player
{
    // One pair of particle emitters and two overlapping voices per local pickaxe.
    internal sealed class RockImpact
    {
        private readonly GameObject root;
        private readonly ParticleSystem chips, dust;
        private readonly Material stone, powder;
        private readonly Mesh shard;
        private readonly AudioSource[] voices = new AudioSource[2];
        private readonly AudioClip[] hits = Resources.LoadAll<AudioClip>("Impacts");
        private int voice;
        private int last = -1;

        public RockImpact(Transform owner, Shader lit)
        {
            root = new GameObject("Rock impact");
            root.transform.SetParent(owner, false);
            chips = Emitter("Shards", .26f, .56f, .037f, .145f);
            var main = chips.main;
            main.gravityModifier = 1;
            var renderer = chips.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            shard = new Mesh
            {
                name = "Rock splinter",
                vertices = new[] {
                    new Vector3(-.6f,0,0), new Vector3(0,.1f,.4f), new Vector3(.5f,0,0),
                    new Vector3(.1f,0,-.32f), new Vector3(.2f,.43f,.1f), new Vector3(0,-.25f,0)
                },
                triangles = new[] {0,1,4, 1,2,4, 2,3,4, 3,0,4, 1,0,5, 2,1,5, 3,2,5, 0,3,5}
            };
            shard.RecalculateNormals();
            renderer.mesh = shard;
            stone = new Material(lit) { color = new Color(.56f,.44f,.35f) };
            stone.SetFloat("_Smoothness", .07f);
            renderer.sharedMaterial = stone;

            dust = Emitter("Powder", .18f, .42f, .42f, 1.15f);
            powder = new Material(Resources.Load<Shader>("RockPowder"));
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = powder;
            var fade = dust.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.36f, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            fade.enabled = true;

            for (int i = 0; i < voices.Length; i++)
            {
                var source = new GameObject("Stone hit");
                source.transform.SetParent(root.transform, false);
                var audio = source.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 1;
                audio.dopplerLevel = 0;
                audio.minDistance = 3;
                audio.volume = .64f;
                voices[i] = audio;
            }
            // Leave all effects in world space while the player walks away.
            root.transform.SetParent(null, true);
        }

        private ParticleSystem Emitter(string name, float minLife, float maxLife, float minSize, float maxSize)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(root.transform, false);
            var particles = obj.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            particles.GetComponent<ParticleSystemRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return particles;
        }

        public void Play(Vector3 point, Vector3 normal)
        {
            if (hits.Length > 0)
            {
                int next = Random.Range(0, hits.Length);
                if (next == last) next = (next + 1) % hits.Length;
                last = next;
                var source = voices[voice];
                voice = (voice + 1) % voices.Length;
                source.transform.position = point;
                source.pitch = Random.Range(.94f, 1.06f);
                source.clip = hits[next];
                source.Play();
            }

            for (int i = 0; i < 24; i++)
            {
                bool powderPuff = i < 7;
                var particle = new ParticleSystem.EmitParams
                {
                    position = point + normal * .08f + Random.insideUnitSphere * .26f,
                    velocity = (normal * Random.Range(1.1f, 3f) + Vector3.up + Random.insideUnitSphere * 2.4f)
                        * (powderPuff ? .36f : 1f),
                    rotation = Random.Range(0f, 360f),
                    angularVelocity = Random.Range(-470f, 470f)
                };
                (powderPuff ? dust : chips).Emit(particle, 1);
            }
        }

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(stone);
            Object.Destroy(powder);
            Object.Destroy(shard);
        }
    }
}
