using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Player
{
    // Three bounded emitters and two impact voices shared across all hand tools.
    internal sealed class RockImpact
    {
        private readonly GameObject root;
        private readonly ParticleSystem chips, dust, sparks;
        private readonly Material stone, powder, glow;
        private readonly Mesh shard;
        private readonly AudioSource[] voices = new AudioSource[2];
        private readonly AudioClip[] hits = Resources.LoadAll<AudioClip>("Impacts");
        private readonly AudioClip ring = Resources.Load<AudioClip>("CrystalRing");
        private readonly AudioClip breakerHit = Resources.Load<AudioClip>("Tools/Clank");
        private readonly AudioClip drillHit = Resources.Load<AudioClip>("Tools/Grind");
        private int voice;
        private int last = -1;

        public RockImpact(Transform owner, Shader lit)
        {
            root = new GameObject("Rock impact");
            root.transform.SetParent(owner, false);
            chips = Emitter("Shards", .26f, .56f, .037f, .145f);
            var main = chips.main;
            main.gravityModifier = 1;
            var shrink = chips.sizeOverLifetime;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0,1), new Keyframe(.67f,.94f), new Keyframe(1,0)));
            shrink.enabled = true;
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
            var shardShader = Resources.Load<Shader>("OreShards");
            stone = shardShader ? new Material(shardShader) : new Material(lit) { color = new Color(.56f,.44f,.35f) };
            renderer.sharedMaterial = stone;

            dust = Emitter("Powder", .28f, .62f, .46f, 1.24f);
            var expand = dust.sizeOverLifetime;
            expand.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0,.35f,1,1.4f));
            expand.enabled = true;
            powder = new Material(Resources.Load<Shader>("RockPowder"));
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = powder;
            var fade = dust.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.36f, 0), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            fade.enabled = true;

            sparks = Emitter("Hot flecks", .09f, .29f, .014f, .036f);
            var sparkMain = sparks.main;
            sparkMain.gravityModifier = .75f;
            glow = new Material(Resources.Load<Shader>("HotFlecks"));
            var trails = sparks.GetComponent<ParticleSystemRenderer>();
            trails.renderMode = ParticleSystemRenderMode.Stretch;
            trails.velocityScale = .025f;
            trails.lengthScale = 1.8f;
            trails.sharedMaterial = glow;
            var cool = sparks.colorOverLifetime;
            cool.color = gradient;
            cool.enabled = true;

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

        private static Color ShardColor(Mineral? mineral) => mineral switch
        {
            Mineral.Coal => new Color(.18f,.23f,.31f),
            Mineral.Iron => new Color(.94f,.38f,.19f),
            Mineral.Gold => new Color(1,.74f,.12f),
            Mineral.Diamond => new Color(.17f,.9f,1),
            Mineral.Crystal => new Color(.83f,.41f,1),
            _ => new Color(.56f,.44f,.35f)
        };

        public void Play(Vector3 point, Vector3 normal, Mineral? mineral, HandTool tool, int tier=0)
        {
            var source = voices[voice];
            voice = (voice + 1) % voices.Length;
            source.transform.position = point;
            source.pitch = Random.Range(.94f, 1.06f);
            bool powered = tool != HandTool.Pick;
            source.volume = powered ? .32f : .64f;
            var mechanical = tool == HandTool.Breaker ? breakerHit : drillHit;
            if (powered && mechanical)
            {
                source.clip = mechanical;
                source.Play();
            }
            else if (hits.Length > 0)
            {
                int next = Random.Range(0, hits.Length);
                if (next == last) next = (next + 1) % hits.Length;
                last = next;
                source.clip = hits[next];
                source.Play();
            }

            if (ring && mineral.HasValue && mineral != Mineral.Coal)
                source.PlayOneShot(ring, mineral == Mineral.Iron ? .32f : .56f);

            var tint = ShardColor(mineral);
            int debris = tier>0 ? 30+6*tier : powered ? 16 : 27;
            int hot = tier>0 ? 18+4*tier : tool == HandTool.Auger ? 11 : powered || mineral.HasValue ? 8 : 4;
            Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.up).normalized;
            Vector3 across = Vector3.Cross(normal,tangent);
            for (int i = 0; i < debris+hot; i++)
            {
                bool powderPuff = i < (tier>0 ? 8+tier*2 : powered ? 4 : 7);
                bool spark = i >= debris;
                float angle = Random.Range(0,2*Mathf.PI);
                var radial = tangent*Mathf.Cos(angle) + across*Mathf.Sin(angle);
                var spray = normal*Random.Range(.7f,2.8f) + radial*Random.Range(.45f,3.8f);
                if (tool == HandTool.Auger) spray += Vector3.Cross(normal,radial)*1.6f;
                var particle = new ParticleSystem.EmitParams
                {
                    startColor = spark ? new Color(1,.475f,.112f) : powderPuff ? Color.white : Color.Lerp(tint, Color.white, Random.Range(0f,.13f)),
                    position = point + normal * .09f + radial * Random.Range(0,.14f),
                    velocity = (spray + Vector3.up*.92f) * (spark ? 1.55f : powderPuff ? .32f : 1),
                    rotation = spark ? 0 : Random.Range(0f, 360f),
                    angularVelocity = spark ? 0 : Random.Range(-470f, 470f)
                };
                if (!powderPuff && !spark && i%5==0)
                {
                    particle.startSize = Random.Range(.14f,.23f);
                    particle.velocity *= .68f;
                }
                if (tier>0)
                {
                    particle.position += radial*Random.Range(.2f,1f+tier*.65f);
                    particle.velocity *= 1.55f+tier*.45f;
                    particle.startSize = powderPuff ? Random.Range(1.3f,2.4f)*tier :
                        spark ? Random.Range(.04f,.09f) : Random.Range(.15f,.46f);
                    particle.startLifetime = powderPuff ? 1.12f : spark ? .35f : .76f;
                    if (spark) particle.startColor = tier==3 ? new Color(.83f,.2f,1) :
                        tier==2 ? new Color(.15f,.9f,1) : new Color(1,.53f,.12f);
                }
                (spark ? sparks : powderPuff ? dust : chips).Emit(particle, 1);
            }
        }

        public void Dispose()
        {
            Object.Destroy(root);
            Object.Destroy(stone);
            Object.Destroy(powder);
            Object.Destroy(glow);
            Object.Destroy(shard);
        }
    }
}
