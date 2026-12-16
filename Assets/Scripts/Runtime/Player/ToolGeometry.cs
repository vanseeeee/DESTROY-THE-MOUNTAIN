using System.Collections.Generic;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    internal enum HandTool { Pick, Breaker, Auger, Corer, Plasma, Resonator }

    // All profiles are in millimetres. Each moving assembly is a single mesh.
    internal sealed partial class ToolGeometry
    {
        private const int Suit=0x235c82, Shell=0xff922c;
        private const int Ink=0x172638, Rubber=0x263645, Iron=0x536e81, Edge=0xacc5cf,
            Brass=0xf5ab39, Copper=0xb15b28, Ivory=0xffedbb, Teal=0x168b90, Mint=0x65ffe3;
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<int> indices = new List<int>();
        private static readonly Vector3 X=Vector3.right, Y=Vector3.up, Z=Vector3.forward;

        private void Face(Vector3 a, Vector3 b, Vector3 c, int color)
        {
            int start=vertices.Count;
            vertices.Add(a*.001f);
            vertices.Add(b*.001f);
            vertices.Add(c*.001f);
            // Two reserved alpha values select uniform dyes in the vertex shaders.
            byte finish = color==Suit ? (byte)61 : color==Shell ? (byte)62 : color == Mint || color == 0xff9dff ? (byte)255 : color == Iron || color == Edge || color == Brass ? (byte)155 : (byte)22;
            var tint = new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,finish);
            for (int i=0;i<3;i++)
            {
                colors.Add(tint);
                indices.Add(start+i);
            }
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color)
        {
            Face(a,b,c,color);
            Face(a,c,d,color);
        }

        private void Tube(Vector3 a, Vector3 b, float r, float end, int color, int sides=12)
        {
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis, Mathf.Abs(Vector3.Dot(axis,Y))>.94f ? Z : Y).normalized;
            var v=Vector3.Cross(axis,u);
            Vector3 last=u;
            for (int j=1;j<=sides;j++)
            {
                float t=2*Mathf.PI*j/sides;
                Vector3 next=j==sides ? u : u*Mathf.Cos(t)+v*Mathf.Sin(t);
                Quad(a+r*last,a+r*next,b+end*next,b+end*last,color);
                Face(a,a+r*next,a+r*last,color);
                Face(b,b+end*last,b+end*next,color);
                last=next;
            }
        }

        private void Housing(Vector3 center, float width, float height, float depth, float bevel, int color)
        {
            float x=width/2, y=height/2, r=bevel;
            var ring=new[] {new Vector3(x,y-r,0),new Vector3(x-r,y,0),new Vector3(r-x,y,0),
                new Vector3(-x,y-r,0),new Vector3(-x,r-y,0),new Vector3(r-x,-y,0),
                new Vector3(x-r,-y,0),new Vector3(x,r-y,0)};
            var back=center-Z*depth/2;
            var front=center+Z*depth/2;
            for(int i=0;i<8;i++)
            {
                var a=ring[i];
                var b=ring[(i+1)%8];
                Quad(back+a,back+b,front+b,front+a,color);
                Face(back,back+b,back+a,color);
                Face(front,front+a,front+b,color);
            }
        }

        private bool external;
        private void Grip(Vector3 palm, int side)
        {
            if (external) return;
            // Flared work jacket, ribbed cuff and reinforced leather palm.
            var wrist=palm+new Vector3(34*side,-27,-51);
            var elbow=palm+new Vector3(152*side,-218,-164);
            var down=(elbow-wrist).normalized;
            Tube(wrist+down*25,elbow,51,82,Suit);
            Tube(wrist+down*66,wrist+down*80,61,64,Teal);
            Tube(wrist+down*68,wrist+down*73,63,64,Ivory);
            Tube(wrist,wrist+down*34,46,54,Ink);
            for(int i=0;i<4;i++) Tube(wrist+down*(6+i*7),wrist+down*(9+i*7),51+i,51+i,Rubber);
            Tube(wrist+down*31,wrist+down*44,56,57,Shell);
            Housing(palm+new Vector3(25*side,0,-18),66,113,68,17,0x743c26);
            Housing(palm+new Vector3(32*side,0,-49),56,83,12,10,0xb6602e);
            for(int j=-1;j<=1;j++)
                Housing(palm+new Vector3(32*side,19*j,-57),42,11,7,4,0x472d2a);
            for(int i=0;i<4;i++)
            {
                var p=palm+Y*(38-25*i);
                float r=13-i*.65f;
                var bend=p+new Vector3(-29*side,0,9);
                var knuckle=p+new Vector3(-21*side,-3,-26);
                Tube(p+new Vector3(31*side,1,18),bend,r,r,0x9a4c26,9);
                Tube(bend,knuckle,r+1,r,0xc57836,9);
                Tube(knuckle,p+new Vector3(16*side,-7,-37),r,r-2,0xe29a50,9);
            }
            var joint=palm+new Vector3(42*side,27,-45);
            var thumb=palm+new Vector3(-5*side,48,-42);
            Tube(wrist,joint,25,21,0xad572b);
            Tube(joint,thumb,22,17,0xe79847);
            Tube(thumb,thumb+new Vector3(-19*side,-13,13),17,14,0xffb966);
        }

        private void Pick(int level)
        {
            Tube(-Y*146,Y*320,23,20,0xa65828);
            Tube(-Y*133,Y*95,25,24,Ink);
            for(int i=0;i<13;i++) Tube(Y*(-130+i*17),Y*(-115+i*17),26,25,Teal);
            Tube(Y*95,Y*108,27,24,Brass);
            Tube(Y*222,Y*268,23,29,Rubber);
            for(int i=0;i<4;i++) Tube(Y*(227+i*10),Y*(231+i*10),26+i,26+i,Copper);
            int trim=level>0 ? Brass : Edge;
            // Tapered, recurved forged blade with separate bevels and polished cutting edge.
            int[] stations={-258,-217,-154,-79,-32,33,96,164,203};
            int[] heights={193,237,281,305,311,310,299,276,258};
            int[] widths={2,12,20,27,32,31,24,19,10};
            int[] depths={2,11,16,22,26,26,25,31,41};
            Vector3[] prev=null;
            for(int i=0;i<stations.Length;i++)
            {
                int w=widths[i], d=depths[i];
                var c=X*stations[i]+Y*heights[i];
                var ring=new[]{c+Y*w,c+Y*(w*.55f)+Z*d,c-Y*(w*.53f)+Z*d,c-Y*w,
                    c-Y*(w*.53f)-Z*d,c+Y*(w*.55f)-Z*d};
                for(int j=0;j<6;j++)
                {
                    int k=(j+1)%6;
                    if(prev!=null) Quad(prev[j],prev[k],ring[k],ring[j],
                        i==1||i==8 ? trim : j==1||j==4 ? Iron : j==3||j==2 ? Rubber : Edge);
                    if(i==0) Face(c,ring[k],ring[j],trim);
                    if(i==8) Face(c,ring[j],ring[k],trim);
                }
                prev=ring;
            }
            Housing(Y*307,79,85,72,13,Ink);
            Housing(Y*307,60,91,78,10,level>=2 ? Teal : Copper);
            Tube(Y*307-Z*39,Y*307-Z*47,22,20,Brass,8);
            Tube(Y*307-Z*47,Y*307-Z*50,13,11,level>=3 ? Mint : Iron,6);
            Tube(Y*350,Y*362,26,21,Brass);
            // Forged grip collar, inset brass pins and two contrasting binding bands.
            for(int s=-1;s<=1;s+=2)
            {
                Tube(Y*307+X*(s*26)-Z*39,Y*307+X*(s*26)-Z*45,4,3,Edge,6);
                Tube(Y*182+X*(s*16)-Z*11,Y*182+X*(s*16)-Z*16,4,3,Brass,8);
            }
            for(int j=0;j<4;j++) Tube(Y*(114+j*6),Y*(118+j*6),23,23,j%2==0?Teal:Rubber);
            Grip(Vector3.zero,1);
        }

        private void Machine(bool drill)
        {
            int paint=drill ? Teal : 0xf38620;
            var center=Y*65;
            if (!drill) Housing(center+Z*98,177,154,225,32,Ink);
            else Tube(center+Z*185,center+Z*212,92,79,Ink,16);
            if (drill)
            {
                Tube(center+Z*10,center+Z*190,107,94,paint,16);
                for (int i=0;i<4;i++)
                    Tube(center+Z*(47+i*32),center+Z*(56+i*32),108-i*2,106-i*2,Iron,16);
                Tube(center-Z*34,center+Z*15,91,109,Teal,16);
                Tube(center-Z*42,center-Z*34,82,91,Edge,16);
                Tube(center-Z*48,center-Z*42,70,72,Ink,16);
                for(int i=0;i<12;i++)
                {
                    float t=i*Mathf.PI/6;
                    var lamp=center+(X*Mathf.Cos(t)+Y*Mathf.Sin(t))*52;
                    Tube(lamp-Z*48,lamp-Z*52,7,6,i<9 ? Mint : Iron,8);
                }
                Tube(center-Z*48,center-Z*55,30,26,Brass,8);
            }
            else
            {
                Housing(center+Z*94,184,158,167,34,paint);
                Housing(center+Z*30,194,163,13,35,Brass);
                Housing(center-Z*18,148,128,26,29,Rubber);
                Housing(center-Z*33,115,91,9,16,Iron);
                Housing(center-Z*40,106,82,9,14,Ink);
                for(int i=0;i<5;i++)
                    Housing(center+new Vector3(-34+i*17,8,-46),10,39,6,3,i==4 ? Brass : Mint);
                for(int i=0;i<6;i++) Housing(center+new Vector3(-92,0,53+i*17),6,63,11,2,Ink);
                for(int i=-1;i<=1;i+=2)
                {
                    Tube(center+X*(75*i)-Z*25,center+X*(75*i)-Z*32,8,7,Edge,6);
                    Tube(center+new Vector3(57*i,63,18),center+new Vector3(57*i,63,175),12,12,Iron);
                }
                Housing(center+Y*83+Z*102,76,15,104,6,Ink);
                for(int i=0;i<3;i++) Housing(center+Y*92+Z*(74+i*25),51,4,9,1,Brass);
            }
            // Braided return lines and captive fasteners on the motor housing.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 clip=center+X*(s*62)+Y*48;
                Vector3 bend=center+X*(s*85)+Y*81+Z*28;
                Vector3 socket=center+X*(s*77)+Y*66+Z*118;
                Tube(clip-Z*20,bend,6,6,Rubber,8);
                Tube(bend,socket,6,6,Rubber,8);
                Tube(socket-Z*8,socket+Z*8,9,9,Brass,8);
                for(int i=0;i<3;i++)
                {
                    Vector3 pin=center+X*(s*72)+Y*(i*24-24);
                    Tube(pin-Z*31,pin-Z*48,6,5,Edge,6);
                    Tube(pin-Z*48,pin-Z*50,3,3,Ink,6);
                }
            }
            Tube(center+Z*205,center+Z*254,79,63,Iron,16);
            Tube(center+Z*230,center+Z*244,76,74,Brass,16);
            for(int i=0;i<6;i++) Tube(center+Z*(254+11*i),center+Z*(264+11*i),61,54,Rubber,16);
            Tube(center+Z*318,center+Z*355,52,40,Edge,16);
            // Rear grip and forward stabilizer.
            var rear=new Vector3(52,-38,-15);
            var front=new Vector3(-188,5,156);
            Tube(rear-Y*68,rear+Y*91,21,22,Rubber);
            Tube(front-Y*70,front+Y*73,21,22,Rubber);
            Tube(front+Y*70,center+Z*183,23,25,Iron);
            Tube(front-Y*70,front-Y*58,26,26,Brass);
            Grip(rear,1);
            Grip(front,-1);
        }

        private void Bit(bool drill)
        {
            Tube(-Z*44,Z*210,29,21,Iron);
            if (!drill)
            {
                Tube(Z*150,Z*218,30,26,Edge,8);
                Tube(Z*218,Z*310,26,3,Iron,8);
                return;
            }
            Tube(Z*210,Z*293,29,3,Edge);
            // Two helical flights with a thick rim.
            for(int side=0;side<2;side++)
            for(int i=0;i<72;i++)
            {
                Vector3 Flight(int j,float r)
                {
                    float t=side*Mathf.PI+j*.225f;
                    return Z*(j*3.5f)+(X*Mathf.Cos(t)+Y*Mathf.Sin(t))*r*(1-.66f*Mathf.Clamp01((j-48)/24f));
                }
                var a=Flight(i,14);var b=Flight(i,59);
                var c=Flight(i+1,59);var d=Flight(i+1,14);
                var step=Z*9;
                Quad(a,d,c,b,Iron);
                Quad(a+step,b+step,c+step,d+step,Edge);
                Quad(b,c,c+step,b+step,Brass);
            }
        }

        private void Advanced(HandTool tool,bool bit)
        {
            bool corer=tool==HandTool.Corer, plasma=tool==HandTool.Plasma;
            int shell=corer ? 0xf2bd35 : plasma ? 0x3278dd : 0x8e51d9;
            int light=corer ? Brass : plasma ? Mint : 0xff9dff;
            if (bit)
            {
                Tube(-Z*32,Z*90,42,76,Ink);
                if (corer)
                {
                    Tube(Z*76,Z*174,92,98,Iron,24);
                    Tube(Z*146,Z*168,101,101,shell,24);
                    for(int i=0;i<12;i++)
                    {
                        float a=i*Mathf.PI/6;
                        var pos=(X*Mathf.Cos(a)+Y*Mathf.Sin(a))*85;
                        Tube(pos+Z*159,pos+Z*224,19,10,Edge,6);
                    }
                }
                else
                {
                    Tube(Z*80,Z*134,57,38,light,16);
                    int count=plasma ? 3 : 6;
                    for(int i=0;i<count;i++)
                    {
                        float a=i*2*Mathf.PI/count;
                        var ray=X*Mathf.Cos(a)+Y*Mathf.Sin(a);
                        var end=ray*(plasma ? 56 : 116)+Z*(plasma ? 235 : 148);
                        Tube(ray*54+Z*31,end,26,19,shell);
                        Tube(end-Z*22,end+Z*6,22,18,light);
                    }
                }
                return;
            }
            var p=Y*65;
            Housing(p+Z*78,190,154,216,36,Ink);
            Housing(p+Z*75,204,163,145,38,shell);
            for(int i=0;i<3;i++)
                Housing(p+Z*(15+i*29),212,173,10,39,Iron);
            Tube(p+Z*150,p+Z*335,86,59,Iron,16);
            for(int i=0;i<4;i++)
            {
                float z=184+i*37;
                Tube(p+Z*z,p+Z*(z+18),92-i*4,89-i*4,light,16);
            }
            Tube(p+Z*325,p+Z*368,78,66,shell,16);
            Housing(p-Z*34,134,91,21,17,Edge);
            Housing(p-Z*47,122,81,12,12,Ink);
            for(int i=-3;i<=3;i++)
                Housing(p-Z*55+X*(14*i),8,42-7*Mathf.Abs(i),5,2,light);
            if (!corer)
            {
                int count=plasma ? 1 : 2;
                for(int i=0;i<count;i++)
                {
                    var q=p+Y*105+X*(plasma ? 0 : i*102-51);
                    Tube(q,q+Z*185,40,36,shell);
                    Tube(q-Z*12,q+Z*7,33,40,Edge);
                    Tube(q-Z*15,q-Z*12,23,23,light);
                }
            }
            var rear=new Vector3(52,-38,-15);
            var front=new Vector3(-188,5,156);
            Tube(rear-Y*68,rear+Y*91,21,22,Rubber);
            Tube(front-Y*70,front+Y*73,21,22,Rubber);
            Tube(front+Y*70,p+Z*183,23,25,Iron);
            Grip(rear,1);
            Grip(front,-1);
        }

        public Mesh Skiff()
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            Housing(Y*28,1160,145,1280,56,Ink);
            Housing(Y*93,1110,55,1230,22,Teal);
            for(int s=-1;s<=1;s+=2)
            {
                var column=X*(s*535);
                Housing(column+Y*205,218,360,1440,58,Brass);
                Tube(column+Y*250-Z*420,column+Y*904+Z*424,34,33,Iron);
                Tube(column+Y*885+Z*406,column+Y*885+Z*826,30,30,Rubber);
                Housing(column+Y*876+Z*726,210,165,460,44,Teal);
                Housing(column+Y*887+Z*488,168,113,35,24,Ink);
                for(int i=-2;i<=2;i++)
                    Housing(column+Y*888+Z*465+X*(i*24),13,62,15,4,Mint);
                for(int j=-1;j<=1;j+=2)
                {
                    var q=X*(s*785)+Z*(j*443);
                    Tube(q-Y*140,q+Y*242,191,249,Iron,20);
                    Tube(q+Y*178,q+Y*222,252,252,Brass,20);
                    Tube(q+Y*242,q+Y*249,202,202,Ink,20);
                    Tube(q+Y*250,q+Y*260,135,130,Mint,20);
                    Tube(q-Y*172,q-Y*119,151,192,Mint,20);
                }
            }
            return Finish("Sky lift");
        }

        // Body, helmet, sleeve and boot each pivot independently.
        // Elliptical sections in millimetres. One mesh per moving segment.
        private void Section(Vector3 a,Vector3 b,float rx,float rz,float tx,float tz,int color)
        {
            Vector3 last=X;
            const int count=16;
            for (int i=1;i<=count;i++)
            {
                float angle=i*2*Mathf.PI/count;
                var next=i==count ? X : X*Mathf.Cos(angle)+Z*Mathf.Sin(angle);
                Vector3 Ring(Vector3 v,float w,float d) => X*(Vector3.Dot(v,X)*w)+Z*(Vector3.Dot(v,Z)*d);
                var p=a+Ring(last,rx,rz);
                var q=a+Ring(next,rx,rz);
                var r=b+Ring(next,tx,tz);
                var s=b+Ring(last,tx,tz);
                Quad(p,s,r,q,color);
                Face(a,p,q,color);
                Face(b,r,s,color);
                last=next;
            }
        }

        internal Mesh Miner(int part)
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            const int suit=Suit, shell=Shell, slate=0x354660, glass=0x143348;
            if (part==0)
            {
                Section(Y*640,Y*793,217,152,229,169,slate);
                Section(Y*780,Y*916,232,174,217,164,suit);
                Section(Y*916,Y*1140,217,164,267,198,suit);
                Section(Y*1140,Y*1230,267,198,219,156,suit);
                Section(Y*1230,Y*1305,219,156,162,136,Ink);
                Section(Y*1261,Y*1292,191,155,192,156,Rubber);
                Section(Y*724,Y*809,239,178,244,181,Ink);
                Housing(Y*766+Z*184,119,72,35,13,Iron);
                Housing(Y*766+Z*204,85,45,9,7,Brass);
                Tube(Y*807+Z*167,Y*1175+Z*202,8,7,Ink,6);
                Housing(Y*1098+Z*210,22,47,10,5,Edge);
                for (int i=-1;i<=1;i+=2)
                {
                    var strap=X*(i*139);
                    Housing(strap+Y*1032+Z*153,61,384,49,12,Ink);
                    Housing(strap+Y*1050+Z*182,45,338,14,7,shell);
                    Housing(strap+Y*1149+Z*191,47,28,8,3,Ivory);
                    Housing(strap+Y*1109+Z*191,47,10,8,3,Ivory);
                    Housing(strap+Y*943+Z*187,100,111,58,17,slate);
                    Housing(strap+Y*970+Z*216,103,43,12,9,Iron);
                    Tube(strap+Y*960+Z*222,strap+Y*960+Z*230,9,9,Brass,8);
                    Housing(X*(i*198)+Y*773+Z*91,109,102,124,21,Copper);
                    Housing(X*(i*198)+Y*787+Z*157,83,27,17,6,Brass);
                    var tank=X*(i*196)-Z*276;
                    Tube(tank+Y*833,tank+Y*1131,54,54,Iron);
                    Tube(tank+Y*1131,tank+Y*1164,54,32,Edge);
                    Tube(tank+Y*895,tank+Y*935,58,58,Ink);
                }
                Housing(Y*990-Z*216,371,490,163,58,Ink);
                Housing(Y*1010-Z*308,328,408,119,46,shell);
                Housing(Y*966-Z*374,273,201,36,26,slate);
                for(int j=0;j<4;j++) Housing(Y*(918+j*29)-Z*395,192,12,11,5,Ink);
                Housing(Y*1113-Z*371,243,30,17,7,Ivory);
                Housing(Y*1148-Z*371,243,9,17,4,Ivory);
                Tube(X*136+Y*1154-Z*305,X*136+Y*1370-Z*305,10,6,Ink,8);
            }
            else if (part==1)
            {
                Section(-Y*187,-Y*117,120,136,201,186,Ink);
                Section(-Y*117,Y*96,201,186,218,214,Rubber);
                Housing(Z*155,408,224,155,78,Ink);
                Housing(Z*222,373,188,47,68,Iron);
                Housing(Z*239,353,172,46,62,glass);
                Housing(Y*49+Z*263,269,29,6,14,0x296486);
                Housing(Y*58+Z*267,212,7,5,3,0x80cee0);
                Housing(-Y*123+Z*165,142,87,86,26,Ink);
                for(int j=-2;j<=2;j++) Housing(X*(j*20)-Y*123+Z*211,9,41,12,4,Iron);
                for(int i=-1;i<=1;i+=2)
                {
                    Tube(X*(i*189),X*(i*240),89,85,Ink);
                    Tube(X*(i*240),X*(i*259),73,61,shell);
                    Tube(X*(i*259),X*(i*266),38,37,Iron);
                    Housing(X*(i*68)-Y*9+Z*265,29,54,11,14,0xa9fff4);
                    Tube(X*(i*106)-Y*119+Z*162,X*(i*106)-Y*119+Z*205,35,32,Iron);
                    Tube(X*(i*106)-Y*119+Z*205,X*(i*106)-Y*119+Z*216,26,25,Ink);
                }
                Section(Y*85+Z*22,Y*110+Z*22,270,287,278,297,shell);
                Section(Y*110,Y*172,245,246,236,231,shell);
                Section(Y*172,Y*231,236,231,184,179,shell);
                Section(Y*231,Y*256,184,179,98,97,shell);
                Section(Y*128,Y*154,248,248,244,245,Ink);
                Housing(Y*221,50,87,316,20,shell);
                Housing(Y*172+Z*226,141,120,91,36,Ink);
                Tube(Y*172+Z*266,Y*172+Z*288,55,53,Iron,16);
                Tube(Y*172+Z*288,Y*172+Z*301,46,40,Mint,16);
                Tube(Y*172+Z*301,Y*172+Z*305,31,30,0xedffff,16);
            }
            else if (part==2)
            {
                Section(-Y*259,Y*5,83,87,113,119,suit);
                Section(Y*5,Y*75,113,119,73,71,suit);
                Tube(-Y*98,-Y*145,109,104,shell);
                Tube(-Y*112,-Y*128,110,108,Ivory);
                Tube(-Y*222,-Y*281,94,83,Rubber);
            }
            else if (part==3)
            {
                Section(-Y*343,Y*12,98,97,122,134,slate);
                Tube(-Y*221,-Y*249,116,114,Ink);
                Housing(Z*115-Y*130,136,133,42,19,Rubber);
                Housing(Z*139-Y*93,140,38,19,8,Iron);
            }
            else if (part==4)
            {
                Tube(-Y*34,Z*134-Y*124,90,78,suit);
                Tube(Z*89-Y*94,Z*125-Y*119,88,84,Ink);
                Tube(Z*112-Y*110,Z*124-Y*119,88,87,shell);
                Housing(Z*181-Y*162,136,137,138,39,Copper);
                for(int j=0;j<4;j++)
                    Housing(Z*239-Y*(122+26*j),125,24,46,10,0xdf9049);
                Housing(Z*159-Y*103,91,44,74,14,0x8e4828);
            }
            else
            {
                Tube(Y*32,-Y*200,96,109,slate);
                Housing(Z*85-Y*17,151,157,63,38,Ink);
                Housing(Z*118-Y*17,123,126,37,29,Iron);
                Tube(-Y*100,-Y*176,113,116,shell);
                Tube(-Y*126,-Y*147,118,118,Ivory);
                Housing(Z*31-Y*238,219,175,297,41,Rubber);
                Housing(Z*137-Y*260,222,115,130,38,Ink);
                Housing(Z*37-Y*328,233,54,341,16,Ink);
                for(int j=0;j<3;j++) Housing(Z*107-Y*(183+j*24),121,11,24,5,Iron);
                Housing(-Z*116-Y*235,157,37,43,10,shell);
            }
            return Finish("Trail miner "+part);
        }

        public Mesh Build(HandTool tool, bool bit=false, int level=0, bool handheldView=true)
        {
            external=!handheldView;
            vertices.Clear(); colors.Clear(); indices.Clear();
            if ((int)tool>=3) Advanced(tool,bit);
            else if (bit) Bit(tool==HandTool.Auger);
            else if (tool==HandTool.Pick) Pick(level);
            else Machine(tool==HandTool.Auger);
            return Finish(tool+(bit ? " bit" : " grip"));
        }

        private Mesh Finish(string name)
        {
            var mesh=new Mesh {name=name};
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
