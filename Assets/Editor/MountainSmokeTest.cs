#if UNITY_EDITOR
using System;
using DestroyTheMountain.Mountain;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Editor
{
    public static class MountainSmokeTest
    {
        [MenuItem("Tools/Destroy the Mountain/Test tunnel (Play Mode)")]
        public static void CheckTunnel()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var root = new GameObject("Temporary mountain test");
            root.transform.position = Vector3.right * 2200;
            try
            {
                var mountain = CreateTestMountain(root);
                var generation = System.Diagnostics.Stopwatch.StartNew();
                mountain.Generate();
                generation.Stop();
                if (mountain.ModifiedPages != 0 || mountain.InitialSamples <= 0)
                    throw new Exception("Invalid initial field.");
                if (mountain.RemovedSamples != 0) throw new Exception("Caves counted as mined rock.");
                Physics.SyncTransforms();
                foreach (var chamber in new[] { new Vector3(54,2,-326),new Vector3(-78,2,-241),
                    new Vector3(178,2,-110),new Vector3(-153,2,100),new Vector3(83,10,-212),
                    new Vector3(-139,48,-90),new Vector3(138,109,42),new Vector3(-41,244,64) })
                {
                    var origin=root.transform.position+chamber;
                    if (!Physics.Raycast(origin,Vector3.up,out var ceiling,32) ||
                        ceiling.distance<6 || !ceiling.collider.transform.IsChildOf(root.transform))
                        throw new Exception($"Missing cave ceiling at {chamber}.");
                }
                int chunks = mountain.ActiveChunks;
                if (!Array.Exists(root.GetComponentsInChildren<MeshFilter>(),
                    filter => filter.name.StartsWith("Ore_", StringComparison.Ordinal)))
                    throw new Exception("No natural outcrops before excavation.");
                var ray = new Ray(root.transform.position + new Vector3(.2f, 1.5f, -460), Vector3.forward);
                if (!HitsRock(root, ray)) throw new Exception("Missing initial collider.");
                var timer = System.Diagnostics.Stopwatch.StartNew();
                for (int z = -450; z <= 450; z += 2)
                    mountain.ApplyDig(new DigCommand(root.transform.position + new Vector3(0, 1.5f, z), 3.2f, 4));
                timer.Stop();
                if (HitsRock(root, ray)) throw new Exception("Tunnel still blocked.");
                var deposits = new System.Collections.Generic.List<GameObject>();
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (!filter.name.StartsWith("Ore_", StringComparison.Ordinal)) continue;
                    var mesh = filter.sharedMesh;
                    if (!mesh || mesh.vertexCount == 0 || filter.GetComponent<Collider>() ||
                        !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0) ||
                        !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) ||
                        !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))
                        throw new Exception("Invalid ore batch or unexpected collider.");
                    deposits.Add(filter.gameObject);
                }
                if (deposits.Count == 0) throw new Exception("Tunnel exposed no ore.");
                if (mountain.RemovedSamples == 0 || mountain.ModifiedPages > 60)
                    throw new Exception("Unexpected volume or edit memory.");
                var probe = new GameObject("Collision probe").transform;
                probe.SetParent(root.transform, false);
                int peak = 0, peakOre = 0;
                for (int z = -450; z <= 450; z += 6)
                {
                    probe.localPosition = new Vector3(0, 1.5f, z);
                    mountain.SetObserver(probe);
                    peak = Mathf.Max(peak, mountain.ActiveColliders);
                    int visible = 0;
                    foreach (var deposit in deposits) if (deposit.activeSelf) visible++;
                    peakOre = Mathf.Max(peakOre, visible);
                    if (visible > 125) throw new Exception("Distant outcrops stayed active.");
                    if (mountain.ActiveColliders > 27) throw new Exception("Collision window too large.");
                }
                if (peakOre == 0) throw new Exception("No ore activated along the tunnel.");
                if (peak == 0) throw new Exception("No tunnel collisions activated.");
                // Cross several chunk boundaries at once, reverse direction and teleport.
                foreach (var point in new[] { new Vector3(1,1,1), new Vector3(-1,37,-1),
                    new Vector3(37,73,37), new Vector3(-1,37,-1), new Vector3(-54,2,-326),
                    new Vector3(138,109,42), new Vector3(0,1.5f,-450) })
                {
                    probe.localPosition = point;
                    mountain.SetObserver(probe);
                    mountain.CheckObserverWindow();
                }
                mountain.SetObserver(null);
                mountain.CheckObserverWindow();
                if (deposits.Exists(deposit => !deposit.activeSelf))
                    throw new Exception("Some outcrops stayed disabled after removing the observer.");
                if (mountain.ActiveColliders != mountain.ActiveChunks || HitsRock(root, ray))
                    throw new Exception("Invalid collision state after leaving and returning.");
                Debug.Log($"Bake {mountain.UsingBake}, peak nearby colliders {peak}. Loaded {chunks} chunks in {generation.ElapsedMilliseconds} ms. " +
                    $"Tunnel open after 451 digs in {timer.ElapsedMilliseconds} ms, {deposits.Count} ore batches, peak {peakOre} active. " +
                    $"{mountain.ModifiedPages} modified pages, {mountain.RemovedSamples} removed samples.");
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
        }

        [MenuItem("Tools/Destroy the Mountain/Test overlapping cuts (Play Mode)")]
        public static void CheckOverlappingCuts()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var root = new GameObject("Temporary overlapping cut test");
            root.transform.position = Vector3.right * 2200;
            var mountain = CreateTestMountain(root);
            mountain.StartCoroutine(VerifyOverlappingCuts(root,mountain));
        }

        private static System.Collections.IEnumerator VerifyOverlappingCuts(GameObject root,
            DestructibleMountain mountain)
        {
            try
            {
                var probe = new GameObject("Observer").transform;
                probe.SetParent(root.transform,false);
                probe.localPosition = Vector3.up*72;
                mountain.SetObserver(probe);
                mountain.Generate();
                UnlockTestPack(mountain,root);
                int start = mountain.RemovedSamples;
                var center = probe.position;
                // Two operations before the next Update, across a three-axis chunk seam.
                foreach (float z in new[] { 0f, 12f })
                {
                    if (mountain.Mine(new DigCommand(center+Vector3.forward*z,11,16)) !=
                        DestructibleMountain.StrikeResult.Hit || !mountain.RebuildPending)
                        throw new Exception("Expected a pending excavation batch.");
                }
                int committed = mountain.RemovedSamples;
                if (committed<=start) throw new Exception("Missing immediate excavation credit.");
                int frames=0;
                while (mountain.RebuildPending && frames++<300) yield return null;
                if (mountain.RebuildPending || mountain.RemovedSamples!=committed)
                    throw new Exception("Batch stalled or modified excavation twice.");
                Physics.SyncTransforms();
                var ray = new Ray(center+new Vector3(.35f,.2f,0),Vector3.forward);
                if (!Physics.Raycast(ray,out var hit,30) || hit.distance<19 ||
                    hit.collider.GetComponentInParent<DestructibleMountain>()!=mountain)
                    throw new Exception("Stale collider or missing tunnel wall after overlapping cuts.");
                Debug.Log($"Overlapping cuts OK in {frames} frames, wall at {hit.distance:F2} m.");
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
        }

        private static void UnlockTestPack(DestructibleMountain mountain, GameObject root)
        {
            var rules = mountain.Balance;
            rules.packCosts = new[] { 1, 1, 1 };
            mountain.Mine(new DigCommand(root.transform.position + Vector3.up*108,3.2f,4));
            mountain.Inventory.Sell(rules);
            for (int i=0;i<MiningState.PackLimit;i++)
                if (!mountain.Inventory.Buy(Upgrade.Pack,rules)) throw new Exception("Could not unlock auto-sale.");
        }

        [MenuItem("Tools/Destroy the Mountain/Benchmark excavation (Play Mode)")]
        public static void BenchmarkExcavation()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            var root = new GameObject("Temporary excavation benchmark");
            root.transform.position = Vector3.right * 2200;
            try
            {
                var mountain = CreateTestMountain(root);
                var probe = new GameObject("Benchmark observer").transform;
                probe.SetParent(root.transform,false);
                mountain.SetObserver(probe);
                mountain.Generate();
                // Fund auto-sale on the temporary inventory only.
                var rules = mountain.Balance;
                var bag = mountain.Inventory;
                UnlockTestPack(mountain,root);
                var minerals = (Mineral[])Enum.GetValues(typeof(Mineral));
                var timer = new System.Diagnostics.Stopwatch();

                void Measure(float radius,float strength,int count,float step,float x,float y)
                {
                    long peak = 0;
                    int deferred = 0;
                    var durations = new long[count];
                    timer.Reset();
                    int start = mountain.RemovedSamples;
                    for (int i=0;i<count;i++)
                    {
                        probe.localPosition = new Vector3(x,y,(i-count/2)*step);
                        int before = mountain.RemovedSamples;
                        long assets = bag.Coins + bag.Value(rules);
                        long ticks = timer.ElapsedTicks;
                        timer.Start();
                        mountain.SetObserver(probe);
                        mountain.Mine(new DigCommand(probe.position,radius,strength));
                        if (mountain.RebuildPending) deferred++;
                        // Include worker time and mesh publication, even in a single-frame loop.
                        mountain.CompleteRebuilds();
                        timer.Stop();
                        durations[i] = timer.ElapsedTicks-ticks;
                        peak = Math.Max(peak,durations[i]);
                        int yieldCount = 0;
                        long value = 0;
                        foreach (var mineral in minerals)
                        {
                            int amount = mountain.LastYield(mineral);
                            yieldCount += amount;
                            value += (long)amount*bag.SalePrice(mineral,rules);
                        }
                        if (mountain.RemovedSamples-before != yieldCount ||
                            bag.Coins + bag.Value(rules) != assets + value || mountain.ActiveColliders > 27)
                            throw new Exception($"Excavation mismatch at radius {radius}, strike {i}.");
                    }
                    int removed = mountain.RemovedSamples-start;
                    if (removed==0) throw new Exception("Benchmark missed the mountain.");
                    Array.Sort(durations);
                    double p95 = 1000.0*durations[(95*count+99)/100-1]/System.Diagnostics.Stopwatch.Frequency;
                    double worst = 1000.0*peak/System.Diagnostics.Stopwatch.Frequency;
                    Debug.Log($"Radius {radius} m, {count} operations, {deferred} deferred, {removed} removed, " +
                        $"mean {timer.Elapsed.TotalMilliseconds/count:F3} ms, p95 {p95:F3} ms, peak {worst:F3} ms.");
                }

                Measure(3.2f,4,270,2,0,1.5f);
                Measure(6.8f,12,120,4,36,45);
                Measure(11,19,90,6,-36,36);
                Measure(29,49.3f,36,13,72,72);
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
        }

        private static DestructibleMountain CreateTestMountain(GameObject root)
        {
            var source = UnityEngine.Object.FindFirstObjectByType<DestructibleMountain>();
            var mountain = root.AddComponent<DestructibleMountain>();
            if (source)
            {
                var current = new SerializedObject(source);
                var temporary = new SerializedObject(mountain);
                temporary.CopyFromSerializedProperty(current.FindProperty("seed"));
                temporary.CopyFromSerializedProperty(current.FindProperty("bake"));
                temporary.ApplyModifiedPropertiesWithoutUndo();
            }
            return mountain;
        }

        [MenuItem("Tools/Destroy the Mountain/Test mining and trade (Play Mode)")]
        public static void CheckTrade()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            foreach (string name in new[] { "Mountain/Strata", "Mountain/Valley", "Mountain/Summer Sky" })
            {
                var shader = Shader.Find(name);
                if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                    throw new Exception($"Missing or invalid shader {name}.");
            }
            foreach (string plate in new[] { "Station/Survey", "Station/Margin", "Station/Scope",
                "Station/Field", "Station/Ribbon", "Station/Console", "Station/Reticle" })
                if (!Resources.Load<Texture2D>(plate)) throw new Exception($"Missing UI texture {plate}.");
            foreach (string atlas in new[] { "Station/Upgrades", "Station/Inventory", "Station/Coin" })
            {
                var texture = Resources.Load<Texture2D>(atlas);
                if (!texture || texture.width != texture.height)
                    throw new Exception($"Missing or invalid station art at {atlas}.");
            }
            var icons = Resources.Load<Texture2D>("Station/HandTools");
            if (!icons || Mathf.Abs(icons.width - 3 * icons.height) > 2)
                throw new Exception("Expected three square hand tool icons in a row.");
            var advanced = Resources.Load<Texture2D>("Station/Advanced");
            if (!advanced || Mathf.Abs(advanced.width - 5 * advanced.height) > 4)
                throw new Exception("Expected three advanced tools and two vehicle icons.");
            var root = new GameObject("Temporary mining test");
            root.transform.position = Vector3.right * 2200;
            try
            {
                var mountain = CreateTestMountain(root);
                mountain.SetObserver(root.transform);
                mountain.Generate();
                var bag = mountain.Inventory;
                var rules = mountain.Balance;
                if (bag.Buy(Upgrade.Head, rules)) throw new Exception("Free upgrade.");

                // A fully enclosed sample at the core is removed exactly once.
                var small = new DigCommand(root.transform.position + Vector3.up * 36, .5f, 4);
                mountain.Mine(small);
                if (bag.Load != 1 || mountain.Mine(small) != DestructibleMountain.StrikeResult.Miss ||
                    bag.Load != 1) throw new Exception("Duplicate or missing loot.");

                bool blocked = false;
                for (int z = -120; z <= 120; z += 2)
                {
                    int before = mountain.RemovedSamples;
                    var result = mountain.Mine(new DigCommand(root.transform.position + new Vector3(0,12,z), 3.2f,4));
                    if (mountain.RemovedSamples != bag.Load || bag.Load > bag.Capacity(rules))
                        throw new Exception("Removed volume and inventory disagree.");
                    if (result != DestructibleMountain.StrikeResult.Full) continue;
                    if (before != mountain.RemovedSamples) throw new Exception("Blocked swing edited terrain.");
                    blocked = true;
                    break;
                }
                if (!blocked) throw new Exception("Backpack never filled.");
                long price = bag.Value(rules);
                if (bag.Sell(rules) != price || bag.Sell(rules) != 0 || bag.Load != 0 || bag.Coins != price)
                    throw new Exception("Sale failed or paid twice.");
                if (!bag.Buy(Upgrade.Head, rules) || bag.Coins != price - rules.headCosts[0] || bag.RadiusFactor <= 1)
                    throw new Exception("Head upgrade failed.");
                CheckCrystalAim(mountain, root);
                Debug.Log($"Mining and trade OK. Sold for {price}, remaining balance {bag.Coins}.");
            }
            finally
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
            }
        }

        // Aim at an actual generated facet. Test the translated mountain in this temporary
        // scene so a world/local space mismatch cannot pass simply because the origin is zero.
        private static void CheckCrystalAim(DestructibleMountain mountain, GameObject root)
        {
            if (!Resources.Load<AudioClip>("CrystalRing") || !Resources.Load<Shader>("OreShards"))
                throw new Exception("Missing crystal feedback assets.");
            var probe = new GameObject("Aim probe").transform;
            probe.SetParent(root.transform, false);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("Ore_", StringComparison.Ordinal)) continue;
                var mesh = filter.sharedMesh;
                if (!mesh) continue;
                // Top faces have two shoulder vertices and one fully exposed tip.
                var uv = mesh.uv;
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                for (int i = 2; i < vertices.Length; i += 3)
                {
                    if (uv[i].x < 1.99f) continue;
                    var point = filter.transform.TransformPoint((vertices[i-2]+vertices[i-1]+vertices[i])/3);
                    var normal = filter.transform.TransformDirection(normals[i]);
                    var ray = new Ray(point + normal*.5f, -normal);
                    probe.position = ray.origin;
                    mountain.SetObserver(probe);
                    Physics.SyncTransforms();
                    if (Physics.Raycast(ray,.51f)) continue;
                    if (!mountain.TryCrystal(ray,.51f,out var hit) ||
                        Vector3.Distance(hit.Point,point) > .003f || mountain.TryCrystal(ray,.49f,out _))
                        throw new Exception("Crystal facet or reach limit mismatch.");
                    var result = mountain.Mine(new DigCommand(hit.DigCenter,3.2f,4f));
                    if (result != DestructibleMountain.StrikeResult.Hit || mountain.LastYield(hit.Kind) < 1)
                        throw new Exception("Crystal strike did not pay the targeted ore.");
                    if (mountain.TryCrystal(ray,.51f,out _))
                        throw new Exception("Excavated crystal can still be targeted.");
                    Debug.Log($"Crystal aim OK. Mined {hit.Kind} from a visible facet.");
                    return;
                }
            }
            throw new Exception("No accessible ore facets for the aim test.");
        }

        private static bool HitsRock(GameObject root, Ray ray)
        {
            Physics.SyncTransforms();
            foreach (var collider in root.GetComponentsInChildren<MeshCollider>())
                if (collider.Raycast(ray, out _, 920)) return true;
            return false;
        }
    }
}
#endif
