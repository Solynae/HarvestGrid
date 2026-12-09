using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Farm sahnesinin yerleşimini kuran editör aracı: bina görselleri, müşteri yolu ve ağaç temizliği.
// Menü: HarvestGrid > Binaları Yerleştir (Play kapalıyken).
public static class FarmModelBuilder
{
    private const string Images = "Assets/_Project/Art/Buildings/";
    private const string ModelName = "Model";
    private const string ShadowName = "Shadow";
    private const string RoadName = "CustomerRoad";

    // ---------- Binalar ----------

    [MenuItem("HarvestGrid/Binaları Yerleştir")]
    private static void PlaceBuildings()
    {
        if (Application.isPlaying) return;

        // Yerleşim: obje, konum, grid'de kapladığı ilk hücre ve boyut.
        // x 13-15 hattı müşteri yoludur, oraya bina konmaz
        MoveBuilding("Silo", new Vector3(17f, 0f, 2f), new Vector2Int(16, 1), new Vector2Int(2, 2));
        MoveBuilding("Ambar", new Vector3(21.5f, 0f, 2.5f), new Vector2Int(20, 1), new Vector2Int(3, 3));
        MoveBuilding("ChickenCoop", new Vector3(17f, 0f, 8f), new Vector2Int(16, 7), new Vector2Int(2, 2));
        MoveBuilding("CowBarn", new Vector3(21.5f, 0f, 8.5f), new Vector2Int(20, 7), new Vector2Int(3, 3));
        MoveBuilding("CompostBin", new Vector3(11.5f, 0f, 2f), new Vector2Int(10, 1), new Vector2Int(3, 2));
        MoveBuilding("WeatherBoard", new Vector3(10.5f, 0f, 12f), new Vector2Int(10, 11), new Vector2Int(1, 2));
        MoveHelipad(new Vector3(19.5f, 0f, 13.5f), new Vector2Int(18, 12));

        // Sahnedeki obje, resim dosyası, ekrandaki genişliği
        PlaceSprite("Silo", "silo", 2.2f);
        PlaceSprite("Ambar", "ambar", 4f);
        PlaceSprite("ChickenCoop", "kumes", 3f);
        PlaceSprite("CowBarn", "ahir", 3.8f);
        PlaceSprite("CompostBin", "kompost", 3.9f);

        BuildRoad();
        ClearPaths();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    // Pist tünele değmesin diye öne alınır (grid objesi ve helikopter prefab'ı birlikte)
    private static void MoveHelipad(Vector3 position, Vector2Int cell)
    {
        MoveBuilding("Helipad", position, cell, new Vector2Int(3, 3));
        foreach (OrderStation station in Object.FindObjectsByType<OrderStation>(FindObjectsSortMode.None))
        {
            if (!station.name.StartsWith("Helipad")) continue;
            Undo.RecordObject(station.transform, "Pist");
            station.transform.position = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(station.transform);
        }
    }

    // Müşterilerin yürüdüğü toprak yol: koyu kenar + açık orta şerit
    private static void BuildRoad()
    {
        GameObject old = GameObject.Find(RoadName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        GameObject road = new GameObject(RoadName);
        Undo.RegisterCreatedObjectUndo(road, "Yol");
        AddStrip(road.transform, "Edge", 2.5f, 0.01f, "M_RoadEdge", new Color(0.72f, 0.55f, 0.32f));
        AddStrip(road.transform, "Middle", 2.1f, 0.02f, "M_Road", new Color(0.9f, 0.74f, 0.48f));
    }

    private static void AddStrip(Transform road, string name, float width, float height, string materialName, Color color)
    {
        const float startZ = -12f;  // haritanın dışından gelir
        const float endZ = 9.8f;    // satış tezgâhında biter
        const float centerX = 14f;

        string path = $"Assets/_Project/Art/Materials/{materialName}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            material.SetFloat("_Smoothness", 0f);
            AssetDatabase.CreateAsset(material, path);
        }

        GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        strip.name = name;
        Object.DestroyImmediate(strip.GetComponent<Collider>()); // tıklamaları engellemesin
        strip.transform.SetParent(road, false);
        strip.transform.position = new Vector3(centerX, height * 0.5f, (startZ + endZ) * 0.5f);
        strip.transform.localScale = new Vector3(width, height, endZ - startZ);
        strip.GetComponent<Renderer>().sharedMaterial = material;
    }

    // Kamera hiç dönmediği için bina, kameraya bakan bir resim olarak konur
    private static void PlaceSprite(string objectName, string imageName, float width)
    {
        Transform building = FindBuilding(objectName);
        Sprite sprite = LoadBuildingSprite($"{Images}{imageName}.png");
        if (building == null || sprite == null) return;

        RemoveOldModel(building);

        GameObject model = new GameObject(ModelName);
        Undo.RegisterCreatedObjectUndo(model, "Bina");
        model.transform.SetParent(building, false);

        SpriteRenderer image = model.AddComponent<SpriteRenderer>();
        image.sprite = sprite;
        // Öndeki bina arkadakinin üstüne çizilir. Değer eksi: ürün ikonu (0) hep en üstte kalır
        image.sortingOrder = -Mathf.RoundToInt((building.position.x + building.position.z) * 10f);

        // Resmin alt kenarı, kameraya en yakın köşeye oturtulur (zeminin içine girmesin)
        Vector3 towardsCamera = new Vector3(-1f, 0f, -1f).normalized;
        model.transform.position = building.position + towardsCamera * (width * 0.5f);
        model.transform.rotation = Camera.main.transform.rotation;
        model.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);

        AddShadow(building, width * 0.8f);

        // Tıklama alanı
        BoxCollider box = building.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(building.gameObject);
        Undo.RecordObject(box, "Collider");
        float height = width * sprite.bounds.size.y / sprite.bounds.size.x * 0.8f;
        box.center = new Vector3(0f, height * 0.5f, 0f);
        box.size = new Vector3(width * 0.7f, height, width * 0.7f);
    }

    // Düz resim havada durmasın diye altına zemine yatık gölge konur
    private static void AddShadow(Transform building, float size)
    {
        Sprite sprite = LoadBuildingSprite(Images + "shadow.png");
        if (sprite == null) return;

        GameObject shadow = new GameObject(ShadowName);
        Undo.RegisterCreatedObjectUndo(shadow, "Gölge");
        shadow.transform.SetParent(building, false);

        SpriteRenderer image = shadow.AddComponent<SpriteRenderer>();
        image.sprite = sprite;
        image.sortingOrder = -1000; // her resmin altında

        // Pivot alt kenarda olduğu için yarım boy geri çekilir
        shadow.transform.position = building.position + new Vector3(0f, 0.03f, -size * 0.5f);
        shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        shadow.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
    }

    // PNG dosyasını, pivotu alt ortada olan bir Sprite olarak içe aktarır
    private static Sprite LoadBuildingSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[Models] Resim bulunamadı: {path}");
            return null;
        }

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        settings.mipmapEnabled = true;
        settings.alphaIsTransparency = true;
        importer.SetTextureSettings(settings);
        importer.maxTextureSize = 1024;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Binayı ve grid'de kapladığı hücreleri birlikte taşır
    private static void MoveBuilding(string objectName, Vector3 position, Vector2Int cell, Vector2Int size)
    {
        Transform building = FindBuilding(objectName);
        if (building == null) return;

        Undo.RecordObject(building, "Bina taşı");
        building.position = position;

        SerializedObject block = new SerializedObject(building.GetComponent<GridBlock>());
        block.FindProperty("cell").vector2IntValue = cell;
        block.FindProperty("size").vector2IntValue = size;
        block.ApplyModifiedProperties();
    }

    // ---------- Çevre ----------

    // Ray, tünel, pist ve müşteri yolunun içinde kalan ağaçları siler
    private static void ClearPaths()
    {
        GameObject forest = GameObject.Find("BorderForest");
        // Tren ve helikopter prefab'ları isimle değil bileşenle bulunur:
        // sahnede aynı adlı boş grid objeleri de var
        OrderStation[] stations = Object.FindObjectsByType<OrderStation>(FindObjectsSortMode.None);
        if (Application.isPlaying || forest == null || stations.Length == 0)
        {
            Debug.LogWarning("[Models] Farm sahnesini açın (Play kapalı).");
            return;
        }

        List<Renderer> blockers = new List<Renderer>();
        foreach (OrderStation station in stations)
            blockers.AddRange(station.GetComponentsInChildren<Renderer>());
        GameObject road = GameObject.Find(RoadName);
        if (road != null) blockers.AddRange(road.GetComponentsInChildren<Renderer>());

        int removed = 0;
        for (int i = forest.transform.childCount - 1; i >= 0; i--)
        {
            GameObject plant = forest.transform.GetChild(i).gameObject;
            if (plant.GetComponentInChildren<Renderer>() == null) continue;

            Bounds bounds = GetBounds(plant);
            if (!blockers.Exists(r => r.bounds.Intersects(bounds))) continue;

            Undo.DestroyObjectImmediate(plant);
            removed++;
        }

        EditorSceneManager.MarkSceneDirty(forest.scene);
        Debug.Log($"[Models] {removed} bitki kaldırıldı.");
    }

    private static Transform FindBuilding(string name)
    {
        GameObject farm = GameObject.Find("Farm");
        Transform building = null;
        if (farm != null)
        {
            foreach (Transform child in farm.transform)
                if (child.name == name && child.GetComponent<GridBlock>() != null) building = child;
        }
        if (building == null) Debug.LogWarning($"[Models] Farm altında '{name}' bulunamadı.");
        return building;
    }

    private static void RemoveOldModel(Transform building)
    {
        for (int i = building.childCount - 1; i >= 0; i--)
        {
            Transform child = building.GetChild(i);
            // Sadece greybox küp ya da önceki model silinir
            if (child.name == "Cube" || child.name == ModelName || child.name == ShadowName || child.name == "ChickenCoop")
                Undo.DestroyObjectImmediate(child.gameObject);
        }
    }

    // ---------- Yardımcılar ----------

    private static Bounds GetBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}
