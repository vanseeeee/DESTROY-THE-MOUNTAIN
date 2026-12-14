using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    // One immutable base per generated scene. Changes always go to runtime meshes.
    [PreferBinarySerialization]
    public sealed class MountainBake : ScriptableObject
    {
        // Increment for incompatible generator or surface extraction changes.
        private const int Version = 4;
        [SerializeField] private int version;
        [SerializeField] private int seed;
        [SerializeField] private float[] heights;
        [SerializeField] private int total;
        [SerializeField] private Vector3Int[] indices;
        [SerializeField] private Mesh[] surfaces;
        [System.Serializable]
        private struct Deposit
        {
            public Mesh Mesh;
            public OreCrystals.Outcrop[] Targets;
        }
        [SerializeField] private Deposit[] deposits;

        internal bool Matches(int worldSeed)
        {
            int side = Across * CellsPerChunkAxis + 1;
            if (version != Version || seed != worldSeed || heights == null || heights.Length != side * side ||
                total <= 0 || indices == null || surfaces == null || surfaces.Length == 0 ||
                deposits == null || deposits.Length != indices.Length ||
                indices.Length != surfaces.Length) return false;
            for (int i = 0; i < surfaces.Length; i++)
            {
                if (!surfaces[i]) return false;
                bool hasTargets = deposits[i].Targets != null && deposits[i].Targets.Length != 0;
                if ((deposits[i].Mesh != null) != hasTargets) return false;
            }
            return true;
        }

        internal RockField Open() => new RockField(heights, total);
        internal int Count => surfaces.Length;
        internal Vector3Int Index(int i) => indices[i];
        internal Mesh Surface(int i) => surfaces[i];
        internal Mesh Outcrop(int i) => deposits[i].Mesh;
        internal OreCrystals.Outcrop[] Targets(int i) => deposits[i].Targets;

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
            var deposits = new System.Collections.Generic.List<Deposit>();
            UnityEditor.AssetDatabase.CreateAsset(data, assetPath);
            foreach (var index in field.SurfaceChunks())
            {
                Mesh mesh = builder.Build(index, field, null, worldSeed);
                if (!mesh) continue;
                mesh.name = $"Rock_{index.x}_{index.y}_{index.z}";
                UnityEditor.AssetDatabase.AddObjectToAsset(mesh, data);
                Mesh crystal = builder.Ore.Finish(null);
                if (crystal)
                {
                    crystal.name = $"Ore_{index.x}_{index.y}_{index.z}";
                    UnityEditor.AssetDatabase.AddObjectToAsset(crystal, data);
                }
                deposits.Add(new Deposit { Mesh = crystal, Targets = builder.Ore.Snapshot() });
                keys.Add(index);
                meshes.Add(mesh);
            }
            data.indices = keys.ToArray();
            data.surfaces = meshes.ToArray();
            data.deposits = deposits.ToArray();
            data.version = Version;
            UnityEditor.EditorUtility.SetDirty(data);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(data);
            return data;
        }
#endif
    }
}
