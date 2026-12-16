using UnityEngine;

namespace DestroyTheMountain.Player
{
    internal static class Workwear
    {
        internal static readonly string[] Names={"Спасатель","Ледник","Малина","Янтарь","Лагуна","Сумерки"};
        private static readonly int[] Jackets={0x235c82,0x437ca5,0x9c3855,0xca632b,0x13716e,0x624da1};
        private static readonly int[] Helmets={0xff922c,0xe4fafc,0xffcb76,0x74e1d3,0xffdf83,0xff86a1};
        internal static int Selected;
        private static Vector4 Tint(int rgb) =>
            new Vector4((rgb>>16)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,1);
        internal static void Apply(Material paint,int index)
        {
            paint.SetVector("_Jacket",Tint(Jackets[index]));
            paint.SetVector("_Helmet",Tint(Helmets[index]));
        }
    }
}
