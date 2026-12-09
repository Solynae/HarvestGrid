using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Çiftliğin etrafına öbek öbek ağaç, çalı, çiçek ve kaya ekleyen editör aracı.
// Menü: HarvestGrid > Doğa Öbekleri Ekle / Ekle (Yoğun) / Doğa Öbeklerini Temizle (Play kapalıyken).
// Yeniden çalıştırınca eskileri silip baştan kurar.
// Hepsi Environment/NatureClusters altına eklenir; Temizle sadece bu objeyi siler, başka hiçbir şeye dokunmaz.
// Aynı seed hep aynı yerleşimi verir; beğenmezsen seed'i değiştirip yeniden çalıştır (Ctrl+Z ile de geri alınır).
public static class NatureClusterTool
{
    const string Root = "NatureClusters";
    const string Nature = "Assets/ThirdParty/Quaternius/Nature/";

    // ---- Ayarlar ----
    const int Seed = 415;
    const float MapMin = 0f, MapMax = 24f;      // çiftlik alanı (buraya öbek konmaz)
    const float MinRing = 1f, MaxRing = 12f;    // çiftlik kenarından ne kadar uzağa
    // Müşteri yolu (x 12.75-15.25) ve köylülerin çıktığı yer: buraya hiçbir şey konmaz
    static readonly Rect Road = new Rect(11.5f, -14f, 5f, 24f); // x 11.5-16.5, z -14..10

    static readonly string[] Trees = { "NormalTree_1", "NormalTree_5", "PineTree_1", "PineTree_5" };
    static readonly string[] Bushes = { "Bush", "Bush_Flowers", "Bush_Large", "Bush_Large_Flowers" };
    static readonly string[] Flowers = { "Flower_1_Clump", "Flower_2_Clump", "Flower_3_Clump", "Flower_4_Clump", "Flower_5_Clump", "Plant_Flowers" };
    static readonly string[] Rocks = { "Rock_1" };

    // Sahnedeki mevcut Quaternius objeleriyle aynı boy (FBX'ler santimetre ölçeğinde geliyor)
    const float TreeScale = 50f, BushScale = 100f, FlowerScale = 113f, RockScale = 100f;

    [MenuItem("HarvestGrid/Doğa Öbekleri Ekle")]
    static void AddNormal() => Add(28, 3.6f, 60);

    [MenuItem("HarvestGrid/Doğa Öbekleri Ekle (Yoğun)")]
    static void AddDense() => Add(45, 3f, 140);

    // clusterCount: öbek sayısı, clusterSpacing: öbek merkezleri arası en az mesafe,
    // fillerCount: öbeklerin arasına tek tek serpiştirilen çiçek/çalı sayısı
    static void Add(int clusterCount, float clusterSpacing, int fillerCount)
    {
        if (Application.isPlaying) { Debug.LogWarning("Play modundan çık, sonra çalıştır."); return; }
        RemoveExisting();

        var rng = new System.Random(Seed);
        GameObject env = GameObject.Find("Environment");
        var root = new GameObject(Root);
        Undo.RegisterCreatedObjectUndo(root, "Doğa öbekleri");
        if (env != null) root.transform.SetParent(env.transform, false);

        var centers = new List<Vector2>();
        int tries = 0, placed = 0;
        while (centers.Count < clusterCount && tries++ < 8000)
        {
            Vector2 c = new Vector2(Range(rng, MapMin - MaxRing, MapMax + MaxRing), Range(rng, MapMin - MaxRing, MapMax + MaxRing));
            float d = DistanceToMap(c);
            if (d < MinRing || d > MaxRing || Road.Contains(c)) continue;
            bool tooClose = false;
            foreach (var o in centers) if ((o - c).sqrMagnitude < clusterSpacing * clusterSpacing) { tooClose = true; break; }
            if (tooClose) continue;
            centers.Add(c);

            var cluster = new GameObject("Cluster_" + centers.Count).transform;
            cluster.SetParent(root.transform, false);
            cluster.position = new Vector3(c.x, 0f, c.y);

            placed += Spawn(rng, cluster, cluster.position, Trees, rng.Next(2, 5), 2.2f, TreeScale, 0.8f, 1.25f);
            placed += Spawn(rng, cluster, cluster.position, Bushes, rng.Next(2, 5), 2.8f, BushScale, 0.8f, 1.2f);
            placed += Spawn(rng, cluster, cluster.position, Flowers, rng.Next(2, 5), 3.0f, FlowerScale, 0.8f, 1.2f);
            if (rng.NextDouble() < 0.35) placed += Spawn(rng, cluster, cluster.position, Rocks, 1, 2.5f, RockScale, 0.7f, 1.2f);
        }

        // Aradaki boşluklar için tek tek çiçek ve çalı
        var fillers = new GameObject("Fillers").transform;
        fillers.SetParent(root.transform, false);
        for (int i = 0, t = 0; i < fillerCount && t < fillerCount * 20; t++)
        {
            Vector2 p = new Vector2(Range(rng, MapMin - MaxRing, MapMax + MaxRing), Range(rng, MapMin - MaxRing, MapMax + MaxRing));
            float d = DistanceToMap(p);
            if (d < 0.6f || d > MaxRing || Road.Contains(p)) continue;
            Vector3 fp = new Vector3(p.x, 0f, p.y);
            bool flower = rng.NextDouble() < 0.6;
            int n = flower ? Spawn(rng, fillers, fp, Flowers, 1, 0f, FlowerScale, 0.7f, 1.1f)
                           : Spawn(rng, fillers, fp, Bushes, 1, 0f, BushScale, 0.6f, 1f);
            placed += n; i += n;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log($"[Doğa] {centers.Count} öbek, {placed} obje eklendi.");
    }

    [MenuItem("HarvestGrid/Doğa Öbeklerini Temizle")]
    static void Clear()
    {
        if (Application.isPlaying) return;
        RemoveExisting();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    static void RemoveExisting()
    {
        GameObject old = GameObject.Find(Root);
        if (old != null) Undo.DestroyObjectImmediate(old);
    }

    static int Spawn(System.Random rng, Transform cluster, Vector3 center, string[] names, int count, float radius, float baseScale, float minMul, float maxMul)
    {
        int n = 0;
        for (int i = 0; i < count; i++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + names[rng.Next(names.Length)] + ".fbx");
            if (asset == null) continue;

            Vector2 off = Random2(rng) * radius;
            Vector3 pos = center + new Vector3(off.x, 0f, off.y);
            if (DistanceToMap(new Vector2(pos.x, pos.z)) < 0.5f || Road.Contains(new Vector2(pos.x, pos.z))) continue;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, cluster);
            go.transform.position = pos;
            // FBX'in kendi dönüşünü (ör. -90 X) koru, üstüne rastgele Y dönüşü ekle
            go.transform.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f) * asset.transform.localRotation;
            go.transform.localScale = Vector3.one * baseScale * Range(rng, minMul, maxMul);
            n++;
        }
        return n;
    }

    // Noktanın çiftlik karesine uzaklığı (içerideyse 0)
    static float DistanceToMap(Vector2 p)
    {
        float dx = Mathf.Max(MapMin - p.x, 0f, p.x - MapMax);
        float dz = Mathf.Max(MapMin - p.y, 0f, p.y - MapMax);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

    static Vector2 Random2(System.Random r)
    {
        float a = Range(r, 0f, Mathf.PI * 2f), d = Mathf.Sqrt((float)r.NextDouble());
        return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
    }
}
