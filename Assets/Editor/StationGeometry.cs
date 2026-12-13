using UnityEngine;

namespace DestroyTheMountain.Editor
{
    internal abstract class StationGeometry
    {
        protected readonly ValleyBuilder.Batch mesh = new ValleyBuilder.Batch();
        protected static readonly Color Spruce = new Color(.028f,.142f,.149f);
        protected static readonly Color Trim = new Color(.92f,.776f,.475f);
        protected static readonly Color Brass = new Color(.96f,.398f,.045f);
        protected static readonly Color Wood = new Color(.365f,.144f,.062f);
        protected static readonly Color Iron = new Color(.043f,.051f,.071f);
        protected static readonly Color Roof = new Color(.62f,.104f,.044f);

        protected void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            int i = mesh.Vertex(a,tint);
            mesh.Vertex(b,tint);
            mesh.Vertex(c,tint);
            mesh.Vertex(d,tint);
            mesh.Triangle(i,i+1,i+2);
            mesh.Triangle(i,i+2,i+3);
        }

        // Tilt in the facade plane is shared by roof sheets, trusses and the trade sign.
        protected void Beam(float x, float y, float z, float w, float h, float depth, Color tint, float tilt = 0)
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

    }
}
