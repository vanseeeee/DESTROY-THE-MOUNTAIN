using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Editor
{
    // Remove the flat teal matte once on import. The artwork remains usable
    // on every panel colour without runtime readback or a custom GUI shader.
    internal sealed class StationIllustrations : AssetPostprocessor
    {
        private bool IsAtlas => assetPath == "Assets/Resources/Station/Inventory.png" ||
                                assetPath == "Assets/Resources/Station/Upgrades.png";

        private void OnPreprocessTexture()
        {
            if (!IsAtlas) return;
            var importer = (TextureImporter)assetImporter;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
        }

        private void OnPostprocessTexture(Texture2D texture)
        {
            if (!IsAtlas) return;
            var pixels = texture.GetPixels32();
            int red = assetPath.EndsWith("Inventory.png") ? 5 : 10;
            for (int i=0; i<pixels.Length; i++)
            {
                var c = pixels[i];
                int r=c.r-red, g=c.g-40, b=c.b-52;
                float distance = Mathf.Sqrt(r*r+g*g+b*b);
                pixels[i].a = (byte)(c.a * Mathf.InverseLerp(8,35,distance));
            }
            if (texture.format != TextureFormat.RGBA32)
                texture.Reinitialize(texture.width,texture.height,TextureFormat.RGBA32,false);
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }
    }
}
