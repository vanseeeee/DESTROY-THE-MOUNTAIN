using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Editor
{
    // Baked by the scene tool. Keep all roots beyond the editable field's footprint.
    internal static partial class ValleyBuilder
    {
        private const int Edge = 200;
        private const int Step = 3;
        private const int Width = Edge * 2 + 1;
        private const int Tile = 40;
        private static readonly Color Moss = new Color(.13f, .29f, .065f);
        private static readonly Color Hay = new Color(.34f, .46f, .092f);

        internal sealed class Batch
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Indices = new List<int>();

            public int Vertex(Vector3 p, Color tint)
            {
                Points.Add(p);
                Colors.Add(tint);
                return Points.Count - 1;
            }

            public void Triangle(int a, int b, int c)
            {
                Indices.Add(a);
                Indices.Add(b);
                Indices.Add(c);
            }

            public Mesh Finish(string name, bool grass = false)
            {
                var mesh = new Mesh { name = name };
                if (Points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(Points);
                mesh.SetColors(Colors);
                mesh.SetTriangles(Indices, 0);
                if (grass)
                {
                    var normals = new List<Vector3>(Points.Count);
                    for (int i = 0; i < Points.Count; i++) normals.Add(Vector3.up);
                    mesh.SetNormals(normals);
                    var bounds = mesh.bounds;
                    bounds.Expand(.4f);
                    mesh.bounds = bounds;
                }
                else mesh.RecalculateNormals();
                return mesh;
            }
        }

        private static float PathDistance(float x, float z) =>
            Mathf.Abs(x - 1.8f * Mathf.Sin((z + 471) * .115f)) + Mathf.Max(0, Mathf.Max(z + 425, -z - 508));

        private static float Patch(float x, float z) => Mathf.PerlinNoise(13 + x * .13f, 20 + z * .13f);

        public static Mesh Ground()
        {
            var land = new Batch();
            for (int z = -Edge*Step; z <= Edge*Step; z += Step)
            for (int x = -Edge*Step; x <= Edge*Step; x += Step)
            {
                float radius = Mathf.Sqrt(x * x + z * z);
                float noise = Mathf.PerlinNoise(9 + x * .012f, 17 + z * .012f);
                float patch = Patch(x, z);
                float rise = Mathf.SmoothStep(0, 1, (radius - 451) / 54);
                float rim = Mathf.SmoothStep(0, 1, (radius - 530) / 67);
                float y = rise * (.35f + noise * 5 + patch) + rim * (38 + 46 * noise + 6 * patch);
                float path = Mathf.SmoothStep(0, 1, PathDistance(x, z) - 1.8f + patch * .65f);
                y *= Mathf.Lerp(.12f, 1, Mathf.SmoothStep(0, 1, PathDistance(x, z) / 9));
                Color meadow = Color.Lerp(Moss, Hay, patch);
                float cool = Mathf.SmoothStep(0,1,(noise-.34f)*3.2f);
                meadow = Color.Lerp(meadow,new Color(.047f,.25f,.135f),cool*.58f);
                Color soil = Color.Lerp(new Color(.33f,.203f,.108f),new Color(.57f,.399f,.217f),patch);
                Color color = Color.Lerp(soil, meadow, path);
                // Excavation exposes the valley floor. Leave bare gravel within the footprint.
                Color gravel = Color.Lerp(new Color(.145f, .103f, .09f), new Color(.31f, .23f, .17f), patch);
                float edge = Mathf.SmoothStep(0, 1, (radius + 2 * patch - 429) / 17);
                color = Color.Lerp(gravel, color, edge);
                color = Color.Lerp(color, new Color(.09f, .18f, .17f), rim);
                if (x>12 && x<100 && z> -525 && z< -450) ShapeLake(x,z,patch,ref y,ref color);
                int i = land.Vertex(new Vector3(x, y, z), color);
                if (x == -Edge*Step || z == -Edge*Step) continue;
                land.Triangle(i - Width - 1, i - 1, i - Width);
                land.Triangle(i, i - Width, i - 1);
            }
            return land.Finish("Valley");
        }

        // Match the exact diagonal and barycentric heights of the collision mesh.
        private static float Height(Vector3[] ground, float x, float z)
        {
            x /= Step;
            z /= Step;
            int u = Mathf.FloorToInt(x), v = Mathf.FloorToInt(z);
            int i = (v + Edge) * Width + u + Edge;
            float a = x - u, b = z - v;
            float right = ground[i + 1].y, far = ground[i + Width].y;
            if (a + b <= 1) return ground[i].y * (1 - a - b) + right * a + far * b;
            return ground[i + Width + 1].y * (a + b - 1) + right * (1 - b) + far * (1 - a);
        }

        public static IEnumerable<Mesh> Vegetation(Mesh ground)
        {
            var rng = new System.Random(481);
            Vector3[] grid = ground.vertices;
            var roots = new List<Vector3>();
            var entrance = new Batch();
            Fir(entrance, new Vector3(-9, Height(grid, -9, -462), -462), 6.8f, .29f,true);
            Fir(entrance, new Vector3(-11, Height(grid, -11, -460), -460), 4.4f, .99f,true);
            Fir(entrance, new Vector3(12, Height(grid, 12, -460), -460), 8.1f, .51f,true);
            Vector3 At(float x, float z) => new Vector3(x,Height(grid,x,z),z);
            TrailTree(entrance,At(-7.7f,-455),6.1f,.68f);
            TrailTree(entrance,At(10,-450),5.5f,.34f);
            TrailTree(entrance,At(-15,-449),4.3f,.17f);
            for (int side = -1; side <= 1; side += 2)
            for (int j = 0; j < 9; j++)
            {
                float z = -448 - j*3.1f + side*.93f*Mathf.Sin(2.3f*j);
                if ((side < 0 && j == 4) || (side > 0 && j == 6)) continue;
                float x = 1.8f*Mathf.Sin((z+471)*.115f) + side*(4.2f+1.31f*Mathf.Sin(j*4+side));
                float phase = (float)rng.NextDouble();
                if (Mathf.Abs(x)<6 && z>-456) continue;
                Grove(entrance,At(x,z),.5f+phase*.47f,phase,false);
                if (j%3 == 1) continue;
                Cluster(entrance,At(x-side*.67f,z-.72f)+Vector3.up*.14f,.34f+phase*.56f,.29f+phase*.4f,
                    new Color(.24f,.255f,.29f),phase*6);
            }
            TrailTree(entrance,At(-6.3f,-447),5.8f,.44f);
            Grove(entrance,At(11,-446),1.04f,.19f,false);
            Grove(entrance,At(9.7f,-445),.74f,.79f,false);
            // Broken groups soften the foot of the distant forest.
            for (int i=0;i<42;i++)
            {
                float x=(i%2==0 ? -1 : 1)*(16+i*.93f);
                float z=-457-6*Mathf.Cos(i*2.47f);
                float v=.5f+.47f*Mathf.Sin(i*4.83f);
                if (i%3==0) Grove(entrance,At(x,z),4+v*5,v,true);
                else Fir(entrance,At(x,z),4+v*7,v);
            }
            // Keep the distribution independent of the forest seed and clear of the garage.
            var verge=new Batch();
            for(int i=0;i<36;i++)
            {
                float side=i%2==0 ? 1 : -1;
                float z=-449-i*.79f;
                float path=1.8f*Mathf.Sin((z+471)*.115f);
                float phase=.5f+.5f*Mathf.Sin(i*2.41f);
                if (z>-456) continue;
                if (phase>.26f)
                    Lupines(verge,At(path+side*(2.22f+phase*1.23f),z),phase);
                for(int j=0;j<5;j++)
                {
                    float r=.042f+.092f*(1+Mathf.Sin(j*3.1f+i))*.5f;
                    float x=path+side*(1.71f+.57f*Mathf.Cos(i*7+j*2));
                    var pebble=At(x,z+.33f*Mathf.Sin(j*4+i));
                    Cluster(entrance,pebble,r*1.36f,r*.54f,new Color(.35f,.254f,.174f),j+i);
                }
            }
            yield return verge.Finish("Grass_lupines",true);
            yield return entrance.Finish("Firs_trail");
            foreach (var mesh in LakeBanks(grid)) yield return mesh;
            yield return Skyline();
            for (int z = -Edge*Step; z < Edge*Step; z += Tile)
            for (int x = -Edge*Step; x < Edge*Step; x += Tile)
            {
                float distance = Mathf.Sqrt((x + 20)*(x + 20) + (z + 20)*(z + 20));
                if (distance < 420 || distance > 570) continue;
                bool trail = x >= -40 && x < 40 && z >= -520 && z < -440;
                roots.Clear();
                var grass = new Batch();
                var forest = new Batch();
                for (int i = 0; i < (trail ? 3500 : 55); i++)
                {
                    float u = x + (float)rng.NextDouble() * Tile;
                    float v = z + (float)rng.NextDouble() * Tile;
                    float r = Mathf.Sqrt(u * u + v * v);
                    if (Mathf.Abs(u)<5.5f && v>-456 && v< -444) continue;
                    if (r < 448 || r > 535 || PathDistance(u, v) < 1.3f) continue;
                    float patch = Patch(u, v);
                    var p = new Vector3(u, Height(grid, u, v), v);
                    if (u>16 && u<90 && v> -516 && v< -453 && (p.y<.28f || LakeDistance(u,v)<1.17f || (u>54 && u<72 && Mathf.Abs(v+480)<12))) continue;
                    if (r > 458 && PathDistance(u, v) > 8 && rng.NextDouble() < (trail ? .006 : .35) * patch * patch * 4)
                    {
                        bool crowded = false;
                        foreach (var root in roots)
                            if (Vector3.Distance(root, p) < 4.2f) { crowded = true; break; }
                        if (crowded) continue;
                        roots.Add(p);
                        float size = 5f + (float)rng.NextDouble() * 9f;
                        float variation = (float)rng.NextDouble();
                        if (variation < .18f) Grove(forest,p,size*.75f,variation*5,true);
                        else Fir(forest,p,size,variation);
                    }
                    else if (trail && r < 499 && rng.NextDouble() < patch + .16f)
                    {
                        float variation = (float)rng.NextDouble();
                        Tuft(grass,p,patch,variation);
                        if (variation > .83f && PathDistance(u,v) < 13 && PathDistance(u,v) > 2.3f)
                            Meadow(grass,p,patch);
                        if (variation < .108f && PathDistance(u,v) < 10)
                            Flowers(forest,p,variation/.07f);
                    }
                }
                if (forest.Points.Count > 0) yield return forest.Finish($"Firs_{x}_{z}");
                if (grass.Points.Count > 0) yield return grass.Finish($"Grass_{x}_{z}", true);
            }
        }

        // Stagger the rings so silhouettes stay irregular even at close range.
        private static void Cluster(Batch batch, Vector3 center, float radius, float height, Color tint, float phase)
        {
            const int count = 8;
            int bottom = batch.Vertex(center - Vector3.up * height, tint * .42f);
            for (int layer = -1; layer <= 1; layer++)
            {
                int start = batch.Points.Count;
                for (int i = 0; i < count; i++)
                {
                    float a = phase + i * (2*Mathf.PI/count) + .23f*layer;
                    float r = radius * (1 - .27f*layer*layer + .12f*Mathf.Sin(3*a + phase));
                    float y = height * (.66f*layer + .12f*Mathf.Sin(5*a));
                    batch.Vertex(center + new Vector3(r*Mathf.Cos(a),y,r*.88f*Mathf.Sin(a)),
                        tint * (.88f + .32f*layer + .09f*Mathf.Cos(a)));
                    int u = start+i, v = start+(i+1)%count;
                    if (layer < 0) batch.Triangle(bottom,u,v);
                    else
                    {
                        batch.Triangle(u-count,u,v);
                        batch.Triangle(u-count,v,v-count);
                    }
                }
            }
            int top = batch.Vertex(center + Vector3.up*height, tint*1.35f);
            for (int i = 0; i < count; i++)
                batch.Triangle(top-count+i,top,top-count+(i+1)%count);
        }

        // Detailed trees are limited to the approaches visible from the path.
        private static void TrailTree(Batch batch,Vector3 root,float size,float phase)
        {
            var bark=new Color(.159f,.067f,.036f);
            var shade=new Color(.023f,.145f,.086f);
            var sun=Color.Lerp(new Color(.29f,.51f,.085f),new Color(.82f,.42f,.043f),phase*phase);
            Vector3 fork=root+new Vector3(.033f,.37f,-.015f)*size;
            Ring(batch,root-Vector3.up*.27f,size*.064f,bark,0,false);
            Ring(batch,root+Vector3.up*(size*.109f),size*.044f,bark,.13f,true);
            Ring(batch,fork,size*.035f,bark,.27f,true);
            Ring(batch,root+Vector3.up*(size*.78f),size*.014f,bark,.32f,true);
            for (int i=0;i<7;i++)
            {
                float a=phase*6+i*2.4f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-dir.z,0,dir.x);
                float rise=i/6f;
                var crown=root+(dir*(.302f-.28f*rise)+Vector3.up*(.576f+.363f*rise))*size;
                var elbow=fork+(dir*.14f+Vector3.up*(.042f+.29f*rise))*size;
                var branch=fork+Vector3.up*(rise*size*.14f);
                Ring(batch,branch,.024f*size,bark,a,false);
                Ring(batch,elbow,.017f*size,bark,a,true);
                Ring(batch,crown,.009f*size,bark,a,true);
                float width=size*(.181f+.036f*Mathf.Cos(3*a));
                var leaf=Color.Lerp(shade,sun,.18f+.66f*rise);
                Cluster(batch,crown,width*1.16f,width*.76f,leaf,a);
                for (int j=0;j<5;j++)
                {
                    float b=j*2.4f+a;
                    var offset=side*Mathf.Sin(b)+dir*Mathf.Cos(b);
                    float d=.53f+.12f*Mathf.Cos(2*b);
                    var center=crown+(offset*.83f+Vector3.up*(.13f+.34f*Mathf.Sin(3*b)))*width;
                    Cluster(batch,center,width*d,width*d*.82f,Color.Lerp(leaf,sun,.17f+.17f*Mathf.Sin(3*b)),b);
                }
            }
        }

        // Two-sided wind mesh. Each raceme tapers from deep blue to pale violet.
        private static void Lupines(Batch batch,Vector3 p,float phase)
        {
            for(int j=0;j<5;j++)
            {
                float angle=j*2.4f+phase*6;
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var side=new Vector3(-dir.z,0,dir.x);
                var foot=p+dir*(j*.099f)-Vector3.up*.043f;
                float height=.83f+.21f*Mathf.Sin(angle);
                var top=foot+Vector3.up*height+dir*.114f;
                int stem=batch.Vertex(foot-side*.016f,new Color(.022f,.11f,.058f,0));
                batch.Vertex(foot+side*.016f,new Color(.022f,.11f,.058f,0));
                batch.Vertex(top,new Color(.34f,.46f,.077f,1));
                batch.Triangle(stem,stem+1,stem+2);
                for(int k=0;k<16;k++)
                {
                    float t=k/16f;
                    float a=angle+k*2.4f;
                    var outwards=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var cross=new Vector3(-outwards.z,0,outwards.x);
                    var basePoint=foot+(top-foot)*(.55f+.45f*t);
                    float r=.087f-.045f*t;
                    var tint=Color.Lerp(new Color(.119f,.058f,.57f,.55f),new Color(.8f,.59f,1,1),t);
                    int n=batch.Vertex(basePoint,tint);
                    var rim=basePoint+outwards*r*.77f+Vector3.up*.042f;
                    batch.Vertex(rim-cross*r*.55f,tint);
                    batch.Vertex(rim+cross*r*.55f,tint);
                    tint.r+=.17f;
                    tint.g+=.14f;
                    batch.Vertex(rim+Vector3.up*.049f-outwards*.014f,tint);
                    batch.Triangle(n,n+1,n+2);
                    batch.Triangle(n+2,n+1,n+3);
                }
            }
        }

        private static void Grove(Batch batch, Vector3 p, float size, float phase, bool tree)
        {
            Color leaf = Color.Lerp(new Color(.047f,.23f,.077f),new Color(.29f,.43f,.049f),phase);
            if (tree)
            {
                Color bark = new Color(.21f,.09f,.04f);
                Ring(batch,p-Vector3.up*.29f,size*.065f,bark,0,false);
                Ring(batch,p+new Vector3(.045f,.32f,0)*size,size*.042f,bark,.15f,true);
                Ring(batch,p+Vector3.up*(size*.63f),size*.03f,bark,.28f,true);
                p += Vector3.up*(size*.56f);
                size *= .31f;
            }
            for (int i = 0; i < 4; i++)
            {
                float a = phase*6 + i*2.0944f;
                var offset = i == 3 ? new Vector3(0,.78f,0)
                    : new Vector3(.58f*Mathf.Cos(a),.17f+i*.17f,.58f*Mathf.Sin(a));
                Cluster(batch,p+offset*size,size*.85f,size*.73f,leaf*(.61f+.17f*i),a);
            }
        }

        private static void Flowers(Batch batch, Vector3 p, float phase)
        {
            Color petal = phase < .34f ? new Color(1,.54f,.018f) :
                phase < .67f ? new Color(.52f,.34f,.98f) : new Color(1,.97f,.81f);
            for (int j = 0; j < 5; j++)
            {
                float angle = phase*6 + j*2.4f;
                Vector3 root = p + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(.12f*j);
                Vector3 head = root + new Vector3(.06f,.34f+.14f*Mathf.Sin(angle),0);
                var edge = new Vector3(.014f,0,0);
                int stem = batch.Vertex(root-edge-Vector3.up*.05f,Moss);
                batch.Vertex(root+edge-Vector3.up*.05f,Moss);
                batch.Vertex(head,Hay);
                batch.Triangle(stem,stem+1,stem+2);
                int center = batch.Vertex(head,new Color(1,.38f,.01f));
                for (int i = 0; i < 10; i++)
                {
                    float a = i*Mathf.PI*.2f;
                    float r = i%2 == 0 ? .095f : .042f;
                    batch.Vertex(head+new Vector3(Mathf.Cos(a),.36f+.48f*Mathf.Sin(a),Mathf.Sin(a))*r,petal);
                    batch.Triangle(center,center+1+(i+1)%10,center+1+i);
                }
            }
        }

        // Double-sided meadow ribbons. The vertex alpha is the wind weight.
        private static void Meadow(Batch batch,Vector3 p,float phase)
        {
            Color baseTint=new Color(.025f,.127f,.061f,0);
            Color leaf=new Color(.23f,.51f,.11f,.48f);
            Color tip=new Color(.54f,.68f,.137f,1);
            for (int i=0;i<8;i++)
            {
                float a=i*2.4f+phase*6;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-dir.z,0,dir.x)*.084f;
                Vector3 middle=p+dir*.23f+Vector3.up*(.26f+.11f*Mathf.Sin(a));
                Vector3 peak=p+dir*(.47f+.12f*Mathf.Cos(3*a))+Vector3.up*(.19f+.18f*phase);
                int start=batch.Vertex(p-Vector3.up*.046f,baseTint);
                batch.Vertex(middle-side,leaf);
                batch.Vertex(middle+Vector3.up*.047f,tip);
                batch.Vertex(middle+side,leaf);
                batch.Vertex(peak,tip);
                batch.Triangle(start,start+1,start+2);
                batch.Triangle(start,start+2,start+3);
                batch.Triangle(start+1,start+4,start+2);
                batch.Triangle(start+2,start+4,start+3);
            }
            for(int i=0;i<3;i++)
            {
                float a=phase*4+i*2.1f;
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-dir.z,0,dir.x);
                var stalk=p+Vector3.up*(.53f+.18f*phase+.046f*i)+dir*.18f;
                int root=batch.Vertex(p-side*.018f,baseTint);
                batch.Vertex(p+side*.018f,baseTint);
                batch.Vertex(stalk+Vector3.up*.22f,tip);
                batch.Triangle(root,root+1,root+2);
                for(int j=0;j<6;j++)
                {
                    var q=stalk+Vector3.up*(j*.037f)+dir*(j*.009f);
                    var fan=side*(j%2==0?1:-1);
                    var gold=new Color(1,.71f,.24f,1);
                    int k=batch.Vertex(q,gold);
                    batch.Vertex(q+fan*.057f+Vector3.up*.078f,new Color(1,.92f,.59f,1));
                    batch.Vertex(q+Vector3.up*.055f,gold);
                    batch.Triangle(k,k+1,k+2);
                }
            }
        }

        private static void Tuft(Batch batch, Vector3 p, float patch, float variation)
        {
            Color baseTint = Color.Lerp(Moss, Hay, patch) * .68f;
            baseTint.a = 0;
            Color tip = Color.Lerp(new Color(.32f, .55f, .085f), new Color(.75f, .69f, .21f), variation * variation);
            float height = .12f + patch * .18f + variation * .2f;
            for (int i = 0; i < 6; i++)
            {
                float angle = variation * 6 + i * 2.4f;
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var side = new Vector3(-dir.z, 0, dir.x) * .046f;
                Vector3 root = p + dir * (.024f * i) - Vector3.up * .055f;
                Vector3 peak = root + Vector3.up * (height * (1 - .08f * i)) + dir * (.06f + .024f * i);
                int a = batch.Vertex(root - side, baseTint);
                batch.Vertex(root + side, baseTint);
                Vector3 bend = root + (peak-root)*.6f - dir*.034f;
                Color middle = Color.Lerp(baseTint,tip,.45f);
                batch.Vertex(bend-side*.68f,middle);
                batch.Vertex(bend+side*.68f,middle);
                batch.Vertex(peak, tip);
                batch.Triangle(a+1,a+3,a+2);
                batch.Triangle(a+2,a+3,a+4);
                batch.Triangle(a, a + 1, a + 2);
            }
        }

        private static void Fir(Batch batch, Vector3 p, float size, float variation, bool detailed=false)
        {
            Color bark = new Color(.135f, .067f, .038f);
            Ring(batch, p - Vector3.up * .52f, size * .028f, bark, 0, false);
            Ring(batch, p + Vector3.up * (size * .72f), size * .012f, bark, 0, true);
            Color leaf = Color.Lerp(new Color(.022f, .115f, .102f), new Color(.115f, .255f, .08f), variation);
            if (variation > .92f) leaf = new Color(.56f, .255f, .036f);
            for (int i = 0; i < 4; i++)
            {
                float angle = variation * 6 + i * .83f;
                float radius = size * (.22f - i * .035f);
                var center = p + new Vector3(.016f * Mathf.Sin(angle), .19f + i * .158f, .012f * i) * size;
                if (detailed)
                {
                    for(int j=0;j<9;j++)
                    {
                        float a=angle+j*(2*Mathf.PI/9);
                        var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        var tip=center+dir*(radius*(1.07f+.19f*Mathf.Sin(3*a)));
                        var baseTint=leaf*(.61f+.075f*i+.125f*Mathf.Sin(5*a));
                        Ring(batch,tip-Vector3.up*(radius*.085f),radius*.05f,baseTint*.62f,a,false);
                        Ring(batch,tip-dir*(radius*.31f)+Vector3.up*(radius*.096f),radius*.375f,baseTint,a,true);
                        Ring(batch,tip-dir*(radius*.68f)+Vector3.up*(radius*.64f),radius*.118f,baseTint*1.6f,a,true);
                    }
                }
                Ring(batch, center, radius * .28f, leaf * .42f, angle, false);
                Ring(batch, center + Vector3.up * (.03f * size), radius, leaf * (.6f + .09f * i), angle, true);
                Ring(batch, center + Vector3.up * (.17f * size), radius * .57f, leaf * (1 + .12f * i), angle, true);
                int peak = batch.Vertex(center + Vector3.up * (.36f * size), leaf * 1.55f);
                for (int j = 0; j < Sides; j++)
                    batch.Triangle(peak - Sides + j, peak, peak - Sides + (j + 1) % Sides);
            }
        }

        // A distant belt beyond the playable rim. No colliders or mining samples.
        private static Mesh Skyline()
        {
            const int segments=448;
            var ridge=new Batch();
            for (int ring=0;ring<=12;ring++)
            for (int i=0;i<segments;i++)
            {
                float a=i*2*Mathf.PI/segments;
                float x=Mathf.Cos(a),z=Mathf.Sin(a);
                float shoulder=Mathf.PerlinNoise(27+x*7,16+z*7);
                float peak=1-Mathf.Abs(Mathf.PerlinNoise(14+x*16,9+z*16)*2-1);
                float t=ring/12f;
                float radius=723+312*t+44*shoulder;
                float rock=Mathf.PerlinNoise(30+x*44+3*t,22+z*44+4*t);
                float height=-26+t*(78+154*shoulder+72*peak+56*rock);
                var tint=Color.Lerp(new Color(.07f,.145f,.17f),new Color(.257f,.28f,.38f),t);
                float snow=Mathf.SmoothStep(0,1,(height-171+33*(rock-.5f))/28);
                tint=Color.Lerp(tint,new Color(.74f,.79f,.89f),snow);
                int k=ridge.Vertex(new Vector3(x*radius,height,z*radius),tint);
                if (ring==0) continue;
                int next=i==segments-1 ? k-i : k+1;
                ridge.Triangle(k-segments,next-segments,k);
                ridge.Triangle(k,next-segments,next);
            }
            return ridge.Finish("Distant ridges");
        }

        private const int Sides = 10;
        private static void Ring(Batch batch, Vector3 center, float radius, Color tint, float phase, bool connect)
        {
            int start = batch.Points.Count;
            for (int i = 0; i < Sides; i++)
            {
                float a = i * 2 * Mathf.PI / Sides + phase;
                float lobe = i % 2 == 0 ? 1f : -.6f;
                float extent = radius * (1 + .11f * Mathf.Sin(a * 3) + .18f * lobe);
                var offset = new Vector3(Mathf.Cos(a), .10f * Mathf.Sin(4 * a) - .18f * lobe, Mathf.Sin(a)) * extent;
                batch.Vertex(center + offset, tint);
                if (!connect) continue;
                int u = start + i, v = start + (i + 1) % Sides;
                batch.Triangle(u - Sides, u, v);
                batch.Triangle(u - Sides, v, v - Sides);
            }
        }
    }
}
