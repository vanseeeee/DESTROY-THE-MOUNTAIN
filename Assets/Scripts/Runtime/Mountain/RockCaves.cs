using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    internal sealed partial class RockField
    {
        // Generated once per world, never counted as player edits. Clone a natural page
        // on the first strike just as we do for pages shared with the mesh worker.
        private readonly sbyte[][] natural = new sbyte[Across*Layers*Across][];
        private readonly bool[] caveChunks = new bool[Across*Layers*Across];

        private static readonly Vector3Int[] Geodes = {
            new Vector3Int(83,10,-212), new Vector3Int(-139,48,-90),
            new Vector3Int(138,109,42), new Vector3Int(-41,244,64)
        };

        internal static float GeodeResonance(Vector3 position)
        {
            float nearest=32;
            foreach (var g in Geodes)
                nearest=Mathf.Min(nearest,Vector3.Distance(position,new Vector3(g.x,g.y,g.z)));
            return Mathf.SmoothStep(0,1,(32-nearest)/16);
        }

        internal static bool IsGeode(int x,int y,int z)
        {
            float px=x*Spacing-HalfWidth, py=y*Spacing, pz=z*Spacing-HalfWidth;
            foreach (var g in Geodes)
            {
                float dx=px-g.x, dy=py-g.y, dz=pz-g.z;
                if (dx*dx+dy*dy+dz*dz < 26*26) return true;
            }
            return false;
        }

        private int FormCaves()
        {
            int air=0;
            // Eastern entrance curves away from the station. Leave rock plugs
            // between galleries so the player has to excavate the last metres.
            for (int i=0;i<=26;i++)
                Chamber(54+9*Mathf.Sin(i*.24f),2,-448+i*4,7,5,7);
            Chamber(54,4,-326,27,15,28);
            Chamber(71,3,-309,16,10,21);
            for (int i=0;i<15;i++)
                Chamber(72+6*Mathf.Sin(i*.31f),3,-293+i*4,6,6,7);
            Chamber(-78,4,-241,29,14,21); // fossil
            Chamber(178,4,-110,23,13,22); // bunker
            Chamber(-153,6,100,36,19,32); // crash site
            Chamber(-179,4,126,21,12,22);
            foreach (var g in Geodes)
            {
                Chamber(g.x,g.y,g.z,21,17,19);
                Chamber(g.x-13,g.y+4,g.z+9,13,11,14);
            }
            return air;

            void Chamber(float cx,float cy,float cz,int rx,int ry,int rz)
            {
                int x0=Mathf.RoundToInt((cx+HalfWidth)/Spacing);
                int y0=Mathf.RoundToInt(cy/Spacing);
                int z0=Mathf.RoundToInt((cz+HalfWidth)/Spacing);
                // Radii in metres are conservative loop bounds in 1.5 m samples.
                for (int z=z0-rz;z<=z0+rz;z++)
                for (int x=x0-rx;x<=x0+rx;x++)
                {
                    float u=(x*Spacing-HalfWidth-cx)/rx, w=(z*Spacing-HalfWidth-cz)/rz;
                    float warp=.09f*Mathf.Sin(.48f*x+.17f*z)+.08f*Mathf.Cos(.51f*z-.25f*x);
                    for (int y=Mathf.Max(0,y0-ry);y<=y0+ry;y++)
                    {
                        float v=(y*Spacing-cy)/ry;
                        float d=u*u+v*v+w*w+warp+.06f*Mathf.Sin(.57f*y+.28f*z)-1;
                        if (d>.22f || Original(x,y,z)<=0) continue;
                        int value=Mathf.Clamp(Mathf.RoundToInt(d*rx*18),-127,127);
                        if (value==0) value=-1;
                        int id=Page(x,y,z), slot=Slot(x,y,z);
                        int current=Read(x,y,z);
                        if (value>=current) continue;
                        if (current>0 && value<0)
                        {
                            air++;
                            openings[id]|=1<<(y%N);
                        }
                        var page=pages[id] ??= new sbyte[N*N*N];
                        natural[id]=page;
                        page[slot]=(sbyte)value;
                        // Surface nets read one sample on either side of a chunk.
                        for (int k=(z-1)/N;k<=(z+1)/N;k++)
                        for (int j=Mathf.Max(0,y-1)/N;j<=(y+1)/N;j++)
                        for (int i=(x-1)/N;i<=(x+1)/N;i++)
                            caveChunks[(k*Layers+j)*Across+i]=true;
                    }
                }
            }
        }
    }
}
