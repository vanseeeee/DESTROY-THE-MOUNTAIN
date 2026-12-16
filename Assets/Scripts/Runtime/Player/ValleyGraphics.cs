using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DestroyTheMountain.Player
{
    // One local camera. Never edit the pipeline asset shared by scenes on disk.
    internal sealed class ValleyGraphics
    {
        internal static readonly string[] Names = { "Качество", "Баланс", "Экономия" };
        internal int Mode { get; private set; }

        private readonly RenderPipelineAsset originalOverride = QualitySettings.renderPipeline;
        private readonly UniversalRenderPipelineAsset source =
            GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        private readonly Light sun = RenderSettings.sun;
        private readonly LightShadows shadows;
        private readonly MeshRenderer[] grass;
        private UniversalRenderPipelineAsset reduced;
        private Vector3 lastPosition;
        private bool positioned;

        internal ValleyGraphics()
        {
            if (sun) shadows = sun.shadows;
            var valley = GameObject.Find("Summer valley");
            grass = valley ? System.Array.FindAll(valley.GetComponentsInChildren<MeshRenderer>(),
                item => !item.forceRenderingOff && item.name.StartsWith("Grass_", System.StringComparison.Ordinal))
                : System.Array.Empty<MeshRenderer>();
        }

        internal void Select(int mode)
        {
            Mode = Mathf.Clamp(mode, 0, Names.Length - 1);
            if (source && Mode != 0)
            {
                if (!reduced)
                {
                    reduced = Object.Instantiate(source);
                    reduced.hideFlags = HideFlags.DontSave;
                }
                reduced.renderScale = Mathf.Min(source.renderScale, Mode == 1 ? .9f : .75f);
                if (QualitySettings.renderPipeline != reduced) QualitySettings.renderPipeline = reduced;
            }
            else if (reduced && QualitySettings.renderPipeline == reduced)
                QualitySettings.renderPipeline = originalOverride;

            if (sun)
                sun.shadows = Mode == 0 ? shadows :
                    Mode == 2 || shadows == LightShadows.None ? LightShadows.None : LightShadows.Hard;
            positioned = false;
            if (Mode == 0)
                foreach (var tile in grass) if (tile) tile.forceRenderingOff = false;
        }

        internal void Track(Vector3 eye)
        {
            if (Mode == 0 || (positioned && (eye - lastPosition).sqrMagnitude < 16f)) return;
            positioned = true;
            lastPosition = eye;
            foreach (var tile in grass)
            {
                if (!tile) continue;
                // Use the nearest edge of each patch. Hysteresis prevents flicker on the boundary.
                bool hidden = tile.forceRenderingOff;
                float range = (Mode == 1 ? 120f : 65f) + (hidden ? 0f : 10f);
                bool distant = tile.bounds.SqrDistance(eye) > range * range;
                if (distant != hidden) tile.forceRenderingOff = distant;
            }
        }

        internal void Dispose()
        {
            Select(0);
            if (reduced) Object.Destroy(reduced);
        }
    }
}
