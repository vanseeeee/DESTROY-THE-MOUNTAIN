using UnityEngine;

namespace DestroyTheMountain.Editor
{
    // One static batch per discovery, resting on the permanent valley floor.
    internal sealed class CaveSites : StationGeometry
    {
        private static readonly Color Glow=new Color(.14f,1.52f,1.85f);
        private static readonly Color Alloy=new Color(.28f,.37f,.49f);

        public Mesh Pool(float rx,float rz)
        {
            int center=mesh.Vertex(new Vector3(0,.24f,0),new Color(1,0,0));
            for (int j=1;j<=6;j++)
            for (int i=0;i<80;i++)
            {
                float a=i*Mathf.PI/40;
                float r=j/6f*(1+.08f*Mathf.Sin(3*a)+.055f*Mathf.Cos(7*a));
                int k=mesh.Vertex(new Vector3(rx*r*Mathf.Cos(a),.24f,rz*r*Mathf.Sin(a)),new Color(1-j/6f,0,0));
                int next=i==79?k-79:k+1;
                if (j==1) mesh.Triangle(center,next,k);
                else
                {
                    mesh.Triangle(k-80,next,k);
                    mesh.Triangle(k-80,next-80,next);
                }
            }
            return mesh.Finish("Underground spring");
        }

        public Mesh Bunker()
        {
            Color concrete=new Color(.29f,.31f,.29f);
            Beam(0,5.3f,0,15,.8f,12,concrete);
            Beam(0,2.5f,5.5f,14,5,1,concrete);
            for (int s=-1;s<=1;s+=2)
            {
                Beam(s*6.6f,2.5f,0,.8f,5,11,concrete);
                Beam(s*4.6f,2.5f,-5.5f,5,5,1,concrete);
                Beam(s*4.76f,1.94f,-6.04f,4.4f,.31f,.09f,Roof);
                Beam(s*4.76f,3.54f,-6.05f,2.64f,1.14f,.13f,Iron);
                for (int l=0;l<5;l++)
                    Beam(s*4.76f,3.14f+l*.2f,-6.16f,2.38f,.085f,.2f,Alloy);
                for (int l=-2;l<=2;l++)
                {
                    Beam(s*7.04f,2.5f,l*2.52f,.45f,5.2f,.41f,Alloy);
                    Beam(s*7.04f,.59f,l*2.52f,.62f,1.18f,.61f,Iron);
                }
                Beam(s*2.15f,2,-6.1f,.32f,4,.32f,Iron);
                for (int j=0;j<6;j++)
                    Beam(s*2.15f,.44f+j*.52f,-6.28f,.31f,.22f,.04f,Brass,s*.37f);
                for (int i=0;i<5;i++)
                {
                    Beam(s*5.8f,1.2f,i*1.6f-3,.9f,2.4f,1.45f,Spruce);
                    Beam(s*5.31f,2,i*1.6f-3,.08f,.1f,.82f,i==2?Glow:Iron);
                }
            }
            Beam(0,4.35f,-5.5f,4.3f,1.3f,1,Iron);
            Beam(0,4.25f,-6.06f,3.8f,.14f,.12f,Glow);
            for (int i=-4;i<=4;i++) Beam(i*1.54f,5.8f,0,.14f,.25f,11.8f,Iron);
            Beam(0,1.1f,4,6,2,1.6f,Iron);
            for (int i=-2;i<=2;i++) Beam(i*1.1f,1.65f,3.17f,.91f,.52f,.1f,i==1?Glow:Spruce);
            return mesh.Finish("Abandoned relay");
        }

        public Mesh Saucer()
        {
            Vector3 Rim(int i,float r,float y)
            {
                float a=i*Mathf.PI/24;
                float x=r*Mathf.Cos(a);
                return new Vector3(x,y+1.4f+x*.21f,r*Mathf.Sin(a));
            }
            void Band(float r,float y,float top,float h,Color c)
            {
                for (int i=0;i<48;i++)
                    Quad(Rim(i,r,y),Rim(i,top,h),Rim(i+1,top,h),Rim(i+1,r,y),c);
            }
            Band(.1f,-1,10,.5f,Iron);
            Band(10,.5f,10,.83f,Glow);
            Band(10,.83f,5,2.1f,Alloy);
            Band(5,2.1f,3.9f,2.28f,Iron);
            Band(3.9f,2.28f,3.2f,4,Spruce);
            Band(3.2f,4,1.8f,5,Spruce);
            Band(1.8f,5,.03f,5.34f,Glow);
            for (int i=0;i<48;i+=3)
            {
                var p=Rim(i,8,1.43f);
                Beam(p.x,p.y,p.z,.52f,.17f,.52f,i%2==0?Glow:Brass,.21f);
            }
            for (int i=0;i<48;i+=12)
            {
                var foot=Rim(i,5,0);
                float h=1.27f+foot.x*.21f;
                Beam(foot.x,h*.5f,foot.z,.47f,h,.47f,Alloy);
                Beam(foot.x,.13f,foot.z,1.64f,.26f,1.64f,Iron);
            }
            return mesh.Finish("Hard landing");
        }

        public Mesh Fossil()
        {
            var bone=new Color(.83f,.67f,.42f);
            for (int i=-20;i<=15;i++)
            {
                float t=i*.62f;
                float y=3.55f-.023f*t*t;
                Beam(t,y,0,.59f,.57f,.62f,bone,-.046f*t);
                if (i<-9 || i>7) continue;
                float size=1-.005f*i*i;
                Beam(t,y+.44f,0,.22f,.76f,.24f,Trim,.22f);
                for (int s=-1;s<=1;s+=2)
                for (int j=0;j<9;j++)
                {
                    float a=j*.29f, b=a+.29f;
                    Vector3 Rib(float f)=>new Vector3(t,y-1.84f*size*(1-Mathf.Cos(f)),s*1.72f*size*Mathf.Sin(f));
                    var p=Rib(a);
                    var q=Rib(b);
                    var u=new Vector3(-s*.105f,0,0);
                    var v=new Vector3(0,.12f*Mathf.Cos(a),s*.12f*Mathf.Sin(a));
                    Quad(p-u+v,p+u+v,q+u+v,q-u+v,bone);
                    Quad(p-u-v,q-u-v,q+u-v,p+u-v,bone);
                    Quad(p-u-v,p-u+v,q-u+v,q-u-v,Trim);
                    Quad(p+u-v,q+u-v,q+u+v,p+u+v,Trim);
                }
            }
            for (int i=0;i<9;i++)
                Beam(-12.7f-i*.52f,.19f,.03f*i*i,.53f,.36f-i*.03f,.52f,bone);
            Beam(10.3f,1.85f,0,2.35f,.48f,1.72f,bone,-.15f);
            Beam(10.7f,.46f,0,3.3f,.33f,1.52f,bone,-.14f);
            for (int s=-1;s<=1;s+=2)
            {
                Beam(11.9f,1.48f,s*.67f,1.62f,.34f,.45f,bone,-.18f);
                Beam(9.48f,1.26f,s*.69f,.31f,1.25f,.31f,bone,.25f);
                for (int j=0;j<8;j++) Beam(10.52f+j*.26f,1.29f-j*.044f,s*.69f,.115f,.52f,.14f,Trim,.13f);
                for (int j=-1;j<=1;j+=2)
                {
                    Beam(j*4,1.96f,s*1.61f,.48f,3.4f,.55f,bone,j*.34f);
                    Beam(j*4.6f,.25f,s*1.61f,1.32f,.45f,.68f,bone);
                }
            }
            return mesh.Finish("Ridgeback skeleton");
        }
    }
}
