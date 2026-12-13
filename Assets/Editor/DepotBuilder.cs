using UnityEngine;

namespace DestroyTheMountain.Editor
{
    // One static vertex-coloured mesh, with the service window facing the trailhead.
    internal sealed class DepotBuilder
    {
        private readonly ValleyBuilder.Batch mesh = new ValleyBuilder.Batch();
        private static readonly Color Spruce = new Color(.028f,.142f,.149f);
        private static readonly Color Trim = new Color(.92f,.776f,.475f);
        private static readonly Color Brass = new Color(.96f,.398f,.045f);
        private static readonly Color Wood = new Color(.365f,.144f,.062f);
        private static readonly Color Iron = new Color(.043f,.051f,.071f);
        private static readonly Color Roof = new Color(.62f,.104f,.044f);

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            int i = mesh.Vertex(a,tint);
            mesh.Vertex(b,tint);
            mesh.Vertex(c,tint);
            mesh.Vertex(d,tint);
            mesh.Triangle(i,i+1,i+2);
            mesh.Triangle(i,i+2,i+3);
        }

        // Tilt in the facade plane is shared by roof sheets, trusses and the trade sign.
        private void Beam(float x, float y, float z, float w, float h, float depth, Color tint, float tilt = 0)
        {
            Vector3 p = new Vector3(x,y,z);
            Vector3 u = new Vector3(Mathf.Cos(tilt),Mathf.Sin(tilt),0) * (w*.5f);
            Vector3 v = new Vector3(-Mathf.Sin(tilt),Mathf.Cos(tilt),0) * (h*.5f);
            Vector3 t = new Vector3(0,0,depth*.5f);
            Quad(p-u-v-t,p-u+v-t,p+u+v-t,p+u-v-t,tint);
            Quad(p-u-v+t,p+u-v+t,p+u+v+t,p-u+v+t,tint);
            Quad(p-u+v-t,p-u+v+t,p+u+v+t,p+u+v-t,tint);
            Quad(p-u-v-t,p+u-v-t,p+u-v+t,p-u-v+t,tint);
            Quad(p+u-v-t,p+u+v-t,p+u+v+t,p+u-v+t,tint);
            Quad(p-u-v-t,p-u-v+t,p-u+v+t,p-u+v-t,tint);
        }

        private void Crate(float x, float y, float z)
        {
            Beam(x,y,z,.82f,.7f,.76f,Wood);
            for (int i = -1; i <= 1; i += 2)
            {
                Beam(x+.35f*i,y,z,.088f,.73f,.81f,Trim*.69f);
                Beam(x,y+.31f*i,z,.86f,.076f,.8f,Trim*.65f);
            }
            Beam(x,y,z-.404f,.86f,.09f,.045f,Trim*.78f,.694f);
        }

        private void Storefront()
        {
            // Dark tool board with warm timber slats, mounted picks and tins.
            Beam(-.85f,1.78f,-1.83f,3.64f,1.69f,.14f,Iron);
            for (int i = 0; i < 10; i++)
                Beam(-2.39f+i*.342f,1.81f,-1.925f,.331f,1.36f,.044f,Wood*(.39f+.06f*(i%3)));
            for (int i = 0; i < 3; i++)
            {
                float x = -2.13f + i*.63f;
                Beam(x,2,-2.015f,.074f,.79f,.075f,Trim,.32f);
                Beam(x-.094f,2.29f,-2.065f,.49f,.107f,.09f,i==2 ? Brass : new Color(.54f,.68f,.78f),.32f);
                Beam(x+.082f,1.76f,-2.06f,.096f,.22f,.092f,Spruce*2,.32f);
            }
            for (int i = 0; i < 2; i++)
            {
                float y = 1.56f + i*.47f;
                Beam(.21f,y,-2.08f,1.24f,.064f,.32f,Trim);
                for (int j = 0; j < 4; j++)
                {
                    float x = -.23f+j*.29f;
                    Beam(x,y+.18f,-2.07f,.215f,.28f,.22f,(i+j)%2==0 ? Brass : Spruce*2);
                    Beam(x,y+.311f,-2.07f,.23f,.046f,.23f,Iron);
                    Beam(x,y+.17f,-2.19f,.126f,.09f,.033f,Trim);
                }
            }

            // Double-sided canvas, with a folded edge and hanging brass lamps.
            for (int i = 0; i < 11; i++)
            {
                float x = -3.05f+i*.4f;
                Color cloth = i%2 == 0 ? Roof*1.35f : Trim;
                Vector3 a = new Vector3(x,2.93f,-1.93f), b = new Vector3(x,2.64f,-3.02f);
                Vector3 span = new Vector3(.4f,0,0);
                Quad(a,a+span,b+span,b,cloth);
                Quad(b,b+span,a+span,a,cloth*.66f);
                Beam(x+.2f,2.55f,-3.02f,.398f,.19f,.044f,cloth);
                Beam(x+.2f,2.455f,-3.02f,.248f,.096f,.044f,cloth);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = -.85f+side*1.91f;
                Beam(x,1.79f,-2,.14f,1.88f,.24f,Trim);
                Beam(x,2.64f,-2.48f,.1f,.09f,1.04f,Iron);
                Beam(x,2.47f,-2.77f,.04f,.33f,.04f,Iron);
                Beam(x,2.18f,-2.77f,.215f,.29f,.215f,new Color(2,1.15f,.23f));
                Beam(x,2.34f,-2.77f,.31f,.08f,.31f,Brass);
                Beam(x,2.02f,-2.77f,.26f,.08f,.26f,Iron);
            }
            Beam(-2.12f,4.14f,.78f,.51f,1.75f,.49f,Wood);
            for (int i = 0; i < 6; i++)
                Beam(-2.12f,4.1f+i*.17f,.78f,.55f,.15f,.53f,Roof*.7f);
            Beam(-2.12f,5.08f,.78f,.69f,.14f,.66f,Iron);
        }

        public Mesh Build()
        {
            Beam(0,.15f,0,6.6f,.36f,3.8f,Iron);
            Beam(0,1.66f,0,6.3f,2.7f,3.5f,Spruce);
            for (int i = -14; i <= 14; i++)
                Beam(i*.22f,1.68f,0,.196f,2.64f,3.54f,Spruce*(i%3==0 ? 1.18f : .91f));
            for (int i = 0; i < 13; i++)
            {
                float width = 6.32f - i*.48f;
                Beam(0,3.04f+i*.108f,0,width,.114f,3.54f,Wood*(.82f+.08f*(i%3)));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Beam(side*3.1f,1.65f,0,.2f,3f,3.69f,Trim);
                for (int i = -7; i <= 7; i++)
                    Beam(side*3.19f,1.63f,i*.215f,.07f,2.61f,.202f,Spruce*(i%2==0 ? .87f : 1f));
                Beam(side*3.25f,1.94f,0,.12f,1.08f,1.84f,Iron);
                for (int i = -1; i <= 1; i++)
                {
                    Beam(side*3.33f,1.94f,i*.56f,.056f,.89f,.52f,new Color(.16f,.335f,.36f));
                    Beam(side*3.38f,1.94f,i*.56f,.065f,.045f,.56f,Trim);
                }
                Beam(side*3.33f,1.36f,0,.34f,.09f,2,Wood);
                Beam(side*3.38f,2.56f,0,.52f,.12f,2.08f,Brass);
                Beam(side*1.84f,3.61f,0,4.14f,.22f,4.64f,Roof,-side*.424f);
                for (int i = -5; i <= 5; i++)
                    Beam(side*1.84f,3.73f,i*.43f,4.11f,.068f,.055f,Roof*.66f,-side*.424f);
                Beam(side*1.84f,3.57f,-2.36f,4.17f,.21f,.14f,Trim,-side*.424f);
            }
            Beam(0,4.51f,0,.25f,.2f,4.79f,Iron);
            Beam(0,2.99f,-1.85f,6.6f,.18f,.18f,Trim);

            Storefront();
            Beam(-.85f,1.05f,-2.06f,4.08f,.18f,.88f,Wood);
            Beam(-.85f,1.12f,-2.08f,4.12f,.064f,.91f,Brass);
            Beam(-.85f,2.6f,-2.05f,4.06f,.16f,.98f,Iron);
            Beam(-.85f,2.49f,-2.25f,2.84f,.07f,.19f,Trim*1.45f);
            Beam(-1.75f,1.3f,-2.16f,.73f,.28f,.42f,Brass);
            Beam(-1.75f,1.48f,-2.16f,.93f,.08f,.5f,Iron);
            Beam(-1.75f,1.31f,-2.38f,.39f,.125f,.05f,Spruce);
            for (int i = 0; i < 3; i++)
                Beam(-1.86f+i*.1f,1.31f,-2.41f,.045f,.055f,.02f,Trim);
            Beam(2.07f,1.55f,-1.83f,1.49f,2.55f,.15f,Iron);
            for (int i = 0; i < 12; i++)
                Beam(2.07f,.43f+i*.194f,-1.94f,1.34f,.166f,.08f,Wood);
            Beam(2.07f,2.12f,-2,1.12f,.84f,.09f,Trim);
            for (int i = 0; i < 3; i++)
                Beam(1.73f+i*.34f,2.12f,-2.07f,.29f,.71f,.07f,Spruce*.56f);

            // Enamel plaque with crossed picks.
            Beam(0,3.5f,-2.45f,1.19f,1.19f,.17f,Iron,.7854f);
            Beam(0,3.5f,-2.55f,1.02f,1.02f,.06f,Brass,.7854f);
            for (int side = -1; side <= 1; side += 2)
            {
                Beam(0,3.45f,-2.61f+side*.01f,.075f,.96f,.06f,Iron,side*.73f);
                Beam(side*.28f,3.76f,-2.64f,.52f,.112f,.07f,Iron,-side*.73f);
            }
            Crate(-2.87f,.36f,-2.35f);
            Crate(-2.73f,1.086f,-2.35f);
            Crate(-3.59f,.36f,-2.01f);
            Crate(-3.74f,.36f,.56f);
            Crate(-3.74f,.36f,1.42f);
            Beam(2.5f,4.6f,.64f,.084f,3.96f,.084f,Iron);
            Beam(3.21f,6.14f,.64f,1.39f,.65f,.036f,Brass);
            Beam(2.74f,6.14f,.64f,.12f,.65f,.056f,Trim);
            return mesh.Finish("Trailhead depot");
        }
    }
}
