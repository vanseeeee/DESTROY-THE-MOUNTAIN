using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Player
{
    // Three bounded emitters and two impact voices shared across hand tools and machines.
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
        private readonly AudioEchoFilter[] echoes = new AudioEchoFilter[2];
        private int voice;
        private int last = -1;

        public RockImpact(Transform owner, Shader lit)
        {
            root = new GameObject("Rock impact");
            root.transform.SetParent(owner, false);
            chips = Emitter("Shards", .26f, .56f, .037f, .145f);
            var main = chips.main;
            main.gravityModifier = 1;
            main.startRotation3D = true;
            main.startSize3D = true;
            main.startSizeY = main.startSizeX;
            main.startSizeZ = main.startSizeX;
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
                var echo=source.AddComponent<AudioEchoFilter>();
                echo.delay=142+i*29;
                echo.decayRatio=.32f;
                echo.wetMix=0;
                echo.dryMix=1;
                echo.enabled=false;
                echoes[i]=echo;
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

        internal void CaveEcho(float amount)
        {
            foreach (var echo in echoes)
            {
                bool active=amount>.015f;
                if (active!=echo.enabled) echo.enabled=active;
                if (active) echo.wetMix=amount*.23f;
            }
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

            if (tier>0)
            {
                if (fracture) source.PlayOneShot(fracture,1.45f);
                Erupt(point,normal,tier,false);
                wakes[cursor]=new Wake { point=point,normal=normal,tier=tier,due=Time.time+.135f };
                cursor=(cursor+1)%wakes.Length;
                return;
            }

            var tint = ShardColor(mineral);
            bool gem=mineral==Mineral.Crystal || mineral==Mineral.Diamond;
            var sparkTint=gem ? Color.Lerp(tint,Color.white,.25f) : new Color(1,.475f,.112f);
            var powderTint=gem ? Color.Lerp(Color.white,tint,.58f) : Color.white;
            int debris = powered ? 16 : 27;
            int hot = tool == HandTool.Auger ? 11 : powered || mineral.HasValue ? 8 : 4;
            Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.up).normalized;
            Vector3 across = Vector3.Cross(normal,tangent);
            for (int i = 0; i < debris+hot; i++)
            {
                bool powderPuff = i < (powered ? 4 : 7);
                bool spark = i >= debris;
                float angle = Random.Range(0,2*Mathf.PI);
                var radial = tangent*Mathf.Cos(angle) + across*Mathf.Sin(angle);
                var spray = normal*Random.Range(.7f,2.8f) + radial*Random.Range(.45f,3.8f);
                if (tool == HandTool.Auger) spray += Vector3.Cross(normal,radial)*1.6f;
                var particle = new ParticleSystem.EmitParams
                {
                    startColor = spark ? sparkTint : powderPuff ? powderTint : Color.Lerp(tint, Color.white, Random.Range(0f,.13f)),
                    position = point + normal * .09f + radial * Random.Range(0,.14f),
                    velocity = (spray + Vector3.up*.92f) * (spark ? 1.55f : powderPuff ? .32f : 1),
                    rotation = spark ? 0 : Random.Range(0f,360f),
                    angularVelocity = powderPuff ? Random.Range(-65f,65f) : 0
                };
                if (!powderPuff && !spark)
                {
                    particle.rotation3D=Random.rotationUniform.eulerAngles;
                    particle.angularVelocity3D=Random.onUnitSphere*Random.Range(190f,520f);
                }
                if (!powderPuff && !spark && i%5==0)
                {
                    float span=Random.Range(.14f,.23f);
                    particle.startSize3D = new Vector3(span,span*.74f,span*(gem ? 1.94f : 1.28f));
                    particle.velocity *= .68f;
                }
                (spark ? sparks : powderPuff ? dust : chips).Emit(particle, 1);
            }
        }

        // Deferred dust and gravel stay at the cut even when the rig drives on.
        // Overload drops only a pending cosmetic aftershock, never a mining command.
        private struct Wake
        {
            public float due;
            public Vector3 point, normal;
            public int tier;
        }
        private readonly Wake[] wakes = new Wake[4];
        private int cursor;
        private readonly AudioClip fracture = Resources.Load<AudioClip>("Tools/Fracture");

        public void Tick(float now)
        {
            for (int i=0;i<wakes.Length;i++)
            {
                var wake=wakes[i];
                if (wake.tier==0 || now<wake.due) continue;
                wakes[i]=default;
                if (now-wake.due<.25f) Erupt(wake.point,wake.normal,wake.tier,true);
            }
        }

        private void Erupt(Vector3 point,Vector3 normal,int tier,bool late)
        {
            float scale=tier==3 ? 2.15f : tier==2 ? 1.35f : 1;
            var heat=tier==3 ? new Color(.83f,.2f,1) :
                tier==2 ? new Color(.15f,.9f,1) : new Color(1,.52f,.10f);
            var tangent=Vector3.Cross(normal,Mathf.Abs(normal.y)>.9f ? Vector3.right : Vector3.up).normalized;
            var across=Vector3.Cross(normal,tangent);
            float phase=Random.Range(0f,2*Mathf.PI);
            int puffs=late ? 10 : 5;
            int stones=late ? 8 : 18+2*tier;
            int count=puffs+stones+(late ? 0 : 24+4*tier);
            for (int i=0;i<count;i++)
            {
                // A golden angle distributes each group around the whole rim.
                float angle=phase+i*2.399963f+Random.Range(-.15f,.15f);
                Vector3 side=tangent*Mathf.Cos(angle)+across*Mathf.Sin(angle);
                bool mist=i<puffs, hot=i>=puffs+stones;
                bool slab=!mist && !hot && !late && (i-puffs)%4==0;
                float radius=late ? Random.Range(.9f,1.65f) : Random.Range(.06f,.65f);
                var position=point+normal*.15f+side*(radius*scale);
                var direction=side;
                if (tier==1) direction+=Vector3.Cross(normal,side)*.44f;
                float speed=mist ? Random.Range(1.05f,2.1f) : hot ? Random.Range(6f,13f) :
                    slab || late ? Random.Range(1.8f,3.8f) : Random.Range(3f,7f);
                var velocity=direction*(speed*scale)+normal*Random.Range(.45f,hot ? 4 : 1.85f);
                velocity+=Vector3.up*(mist ? .75f : late ? .65f : 2.1f);
                // The valley has a solid floor at y=0. Redirect low jets along it.
                if (position.y<.14f) position.y=.14f;
                if (position.y<.9f && velocity.y<0) velocity.y*=-.42f;
                float life=mist ? (late ? 1.24f : .65f) : hot ? Random.Range(.16f,.38f) :
                    late ? .48f : Random.Range(.54f,.91f);
                float size=mist ? (late ? 2.65f : 1.72f)*scale : hot ? Random.Range(.045f,.092f) :
                    slab ? Random.Range(.44f,.67f) : Random.Range(.09f,.25f);
                Color tint=mist ? Color.Lerp(Color.white,heat,.12f) : hot ? Color.Lerp(heat,Color.white,Random.Range(0,.35f)) :
                    Color.Lerp(new Color(.16f,.12f,.10f),new Color(.65f,.49f,.31f),Random.Range(0f,1f));
                var particle=new ParticleSystem.EmitParams
                {
                    position=position, velocity=velocity, startLifetime=life, startSize=size,
                    startColor=tint, rotation=hot ? 0 : Random.Range(0f,360f),
                    angularVelocity=hot ? 0 : Random.Range(-1f,1f)*(mist ? 65 : 540)
                };
                if (!hot && !mist)
                {
                    particle.rotation3D=Random.rotationUniform.eulerAngles;
                    particle.angularVelocity3D=Random.onUnitSphere*(slab ? 210 : 480);
                    if (slab) particle.startSize3D=new Vector3(size,size*.52f,size*1.3f);
                }
                (hot ? sparks : mist ? dust : chips).Emit(particle,1);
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
