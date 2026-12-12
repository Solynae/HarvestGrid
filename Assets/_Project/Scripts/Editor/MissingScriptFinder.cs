using UnityEditor;
using UnityEngine;

// Sadece editörde çalışır (Editor klasöründe olduğu için build'e girmez).
// Menü: Tools > HarvestGrid > ...
public static class MissingScriptFinder
{
    [MenuItem("Tools/HarvestGrid/Eksik Scriptleri Bul")]
    static void Find() => Run(false);

    [MenuItem("Tools/HarvestGrid/Eksik Scriptleri Temizle")]
    static void Clean() => Run(true);

    static void Run(bool remove)
    {
        int found = 0;

        // 1) Açık sahnedeki tüm objeler (gizli/kapalı olanlar dahil)
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            found += Check(go, remove, "Sahne");

        // 2) Projedeki tüm prefab'lar
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                n += Check(t.gameObject, remove, "Prefab " + path);
            if (remove && n > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            found += n;
        }

        Debug.Log(found == 0 ? "[MissingScriptFinder] Eksik script yok."
                             : $"[MissingScriptFinder] Toplam {found} eksik script {(remove ? "silindi" : "bulundu")}.");
    }

    static int Check(GameObject go, bool remove, string where)
    {
        int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (n == 0) return 0;
        // Konsolda bu satıra tıklayınca obje seçilir (sahnedekiler için)
        Debug.LogWarning($"[MissingScriptFinder] {where}: '{go.name}' objesinde {n} eksik script", go);
        if (remove)
        {
            Undo.RegisterCompleteObjectUndo(go, "Remove missing scripts");
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
        }
        return n;
    }
}
