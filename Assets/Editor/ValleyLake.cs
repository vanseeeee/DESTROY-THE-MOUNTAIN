using System.Collections.Generic;
using UnityEngine;

namespace DestroyTheMountain.Editor
{
    internal static partial class ValleyBuilder
    {
        private const float Waterline=-.07f;

        private static float LakeDistance(float x,float z)
        {
            float u=(x-42)/20, v=(z+480)/16;
            return Mathf.Sqrt(u*u+v*v)+.065f*Mathf.Sin(z*.57f+x*.15f)+.047f*Mathf.Cos(x*.7f-z*.19f);
        }

        // Sculpt the actual collision grid. Shallows stay below waist height.
        private static void ShapeLake(float x,float z,float patch,ref float y,ref Color color)
        {
            float r=LakeDistance(x,z);
            float shore=Mathf.SmoothStep(0,1,(r-.88f)/.58f);
            float bowl=-.97f+1.32f*Mathf.SmoothStep(0,1,(r-.6f)/.47f);
            y=Mathf.Lerp(bowl,y,shore);
            color=Color.Lerp(new Color(.49f,.376f,.21f),color,Mathf.SmoothStep(0,1,(r-.92f)/.23f));
            float bluff=Mathf.SmoothStep(0,1,(x-57)/6)*Mathf.SmoothStep(0,1,(96-x)/25)
                *Mathf.SmoothStep(0,1,(26-Mathf.Abs(z+480))/16);
            float lip=Mathf.SmoothStep(0,1,(7-Mathf.Abs(z+480))/2);
            float ledge=bluff*Mathf.Lerp(13+5*patch,14.2f+.17f*Mathf.Sin(z),lip);
            y*=1-bluff*lip;
            y+=ledge;
            color=Color.Lerp(color,new Color(.168f,.182f,.216f),Mathf.SmoothStep(0,1,ledge*.21f));
        }

        private static IEnumerable<Mesh> LakeBanks(Vector3[] grid)
        {
            var rocks=new Batch();
            var grass=new Batch();
            Vector3 At(float x,float z) => new Vector3(x,Height(grid,x,z),z);
            for (int i=0;i<120;i++)
            {
                float a=i*2*Mathf.PI/120;
                float r=1.07f+.09f*Mathf.Sin(i*.73f);
                float x=42+20*r*Mathf.Cos(a),z=-480+16*r*Mathf.Sin(a);
                if (x>54 && Mathf.Abs(z+480)<6) continue;
                float v=.5f+.5f*Mathf.Sin(i*2.39f);
                var p=At(x,z);
                if (i%4==0 || v<.2f)
                {
                    float size=.36f+v*v*1.52f;
                    Cluster(rocks,p,size,size*.71f,new Color(.21f,.226f,.26f),a);
                }
                else
                {
                    for (int j=0;j<7;j++)
                    {
                        var root=At(x+.55f*Mathf.Cos(j*2.4f),z+.6f*Mathf.Sin(j*2.4f));
                        Tuft(grass,root,v,(j+1)*.12f);
                    }
                    if (i%3==0) Lupines(grass,p,v);
                }
            }

            // Offset the rock faces on both sides of the falling water.
            for (int side=-1;side<=1;side+=2)
            for (int i=0;i<12;i++)
            {
                float z=-480+side*(6+i*1.28f);
                float x=59+2*Mathf.Cos(i*1.8f+side);
                float h=3.4f+1.6f*Mathf.Sin(i*.73f+side);
                var p=At(x,z);
                Cluster(rocks,p,3.8f,h,new Color(.183f,.179f,.203f),i);
                Cluster(rocks,p+Vector3.up*(h*.69f),3.16f,h*.38f,new Color(.105f,.21f,.084f),i+.4f);
                if (i%3==0) Fir(rocks,At(64+3*Mathf.Cos(i+side),z),6+3*Mathf.Sin(i+side),.28f+i*.05f,true);
            }
            for (int i=0;i<18;i++)
            {
                float z=-480+12*Mathf.Cos(i*2.4f);
                float x=54+1.2f*Mathf.Sin(i*2.37f);
                if (Mathf.Abs(z+480)<4.4f) continue;
                float r=.63f+.31f*(i%4);
                Cluster(rocks,At(x,z)+Vector3.up*.39f,r,r*.79f,new Color(.122f,.155f,.18f),i);
            }
            for (int i=0;i<17;i++)
            {
                float z=-480+19*Mathf.Sin(i*2.4f);
                float x=43+16*Mathf.Cos(i*2.4f);
                if (Mathf.Abs(z+480)<15) continue;
                TrailTree(rocks,At(x,z),5+i%4,(.17f*i)%1);
            }
            yield return rocks.Finish("Firs_cascade");
            yield return grass.Finish("Grass_lakeshore",true);
        }

        internal static Mesh Cascade(Mesh ground)
        {
            var grid=ground.vertices;
            var water=new Batch();
            // The red channel holds normalized depth, green identifies the falls.
            const int row=49;
            for (int z=-501;z<=-459;z++)
            for (int x=18;x<=66;x++)
            {
                float depth=Mathf.Clamp01((Waterline-Height(grid,x,z))/.90f);
                int i=water.Vertex(new Vector3(x,Waterline,z),new Color(depth,0,0));
                if (x==18 || z==-501) continue;
                water.Triangle(i-row-1,i-1,i-row);
                water.Triangle(i,i-row,i-1);
            }
            void Curtain(float offset,float width,float phase)
            {
                const int strips=12;
                for (int k=0;k<=24;k++)
                for (int j=0;j<=strips;j++)
                {
                    float u=(float)j/strips,t=k/24f;
                    float z=-480+offset+(u-.5f)*width;
                    float top=Height(grid,63,z)+.34f;
                    float drift=.16f*Mathf.Sin(phase+u*12)*t;
                    var point=new Vector3(64-10*t+drift,Mathf.Lerp(top,-.64f,t*t),
                        z+(u-.5f)*t*.8f+.17f*Mathf.Sin(phase+t*4));
                    int i=water.Vertex(point,new Color(t,1,u));
                    if (k==0 || j==0) continue;
                    water.Triangle(i-strips-2,i-1,i-strips-1);
                    water.Triangle(i,i-strips-1,i-1);
                }
            }
            Curtain(-3.9f,1.32f,0);
            Curtain(-.32f,3.5f,1);
            Curtain(3.1f,.88f,2);
            return water.Finish("Silver cascade");
        }
    }
}
