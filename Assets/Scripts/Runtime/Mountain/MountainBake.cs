using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    // One immutable base per generated scene. Changes always go to runtime meshes.
    [PreferBinarySerialization]
    public sealed class MountainBake : ScriptableObject
    {
        // Increment for incompatible generator or surface extraction changes.
        private const int Version = 2;
        [SerializeField] private int version;
        [SerializeField] private int seed;
        [SerializeField] private float[] heights;
        [SerializeField] private int total;
        [SerializeField] private Vector3Int[] indices;
        [SerializeField] private Mesh[] surfaces;

        internal bool Matches(int worldSeed)
        {
            int side = Across * Resolution + 1;
            if (version != Version || seed != worldSeed || heights == null || heights.Length != side * side ||
                total <= 0 || indices == null || surfaces == null || surfaces.Length == 0 ||
                indices.Length != surfaces.Length) return false;
            foreach (var mesh in surfaces)
                if (!mesh) return false;
            return true;
        }

        internal RockField Open() => new RockField(heights, total);
        internal int Count => surfaces.Length;
        internal Vector3Int Index(int i) => indices[i];
        internal Mesh Surface(int i) => surfaces[i];

#if UNITY_EDITOR
        public static MountainBake Create(int worldSeed, string assetPath)
        {
            var data = CreateInstance<MountainBake>();
            var field = new RockField(worldSeed);
            data.heights = field.Heights;
            data.total = field.InitialSamples;
            data.seed = worldSeed;
            var builder = new IsoSurfaceBuilder();
            var keys = new System.Collections.Generic.List<Vector3Int>();
            var meshes = new System.Collections.Generic.List<Mesh>();
            UnityEditor.AssetDatabase.CreateAsset(data, assetPath);
            foreach (var index in field.SurfaceChunks())
            {
                Mesh mesh = builder.Build(index, field, null, worldSeed);
                if (!mesh) continue;
                mesh.name = $"Rock_{index.x}_{index.y}_{index.z}";
                UnityEditor.AssetDatabase.AddObjectToAsset(mesh, data);
                keys.Add(index);
                meshes.Add(mesh);
            }
            data.indices = keys.ToArray();
            data.surfaces = meshes.ToArray();
            data.version = Version;
            UnityEditor.EditorUtility.SetDirty(data);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(data);
            return data;
        }
#endif
    }
}
