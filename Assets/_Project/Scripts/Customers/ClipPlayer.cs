using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Mixamo animasyonlarını Animator Controller dosyası olmadan oynatır (2. Kişi).
// Hırsız ve köylüler kullanır. Klipler kodla bir karıştırıcıya (mixer) bağlanır;
// Play ile klip değişince eski klip yavaşça kısılır, yenisi açılır (0.2 sn geçiş).
// Zaman TimeManager.GameDeltaTime ile ilerler: oyun durunca (menü, Zesna) animasyon da durur.
public class ClipPlayer : MonoBehaviour
{
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationClipPlayable[] clips;
    bool[] loops;
    float[] weights;
    int target = -1;
    Transform hipsBone;
    Vector3 hipsRest;   // kalçanın başlangıçtaki yeri (iskeletin kendi uzayında)

    // model: iskeletli model. clips: oynatılacak klipler (boş olanlar atlanır). loops: hangileri dönsün.
    public void Init(GameObject model, AnimationClip[] clipList, bool[] loopList)
    {
        // Animator, iskeletin kökü olan "mixamorig:Hips" kemiğinin bir üstünde olmalı.
        // Mixamo'dan gelen dosyada bu modelin kendisi, Blender'dan çıkanda araya giren "Armature" objesi.
        Transform hips = FindDeep(model.transform, "mixamorig:Hips");
        GameObject host = hips != null && hips.parent != null ? hips.parent.gameObject : model;
        hipsBone = hips;
        if (hips != null) hipsRest = hips.localPosition;
        foreach (var other in model.GetComponentsInChildren<Animator>()) if (other.gameObject != host) other.enabled = false;
        var animator = host.GetComponent<Animator>();
        if (animator == null) animator = host.AddComponent<Animator>();
        animator.applyRootMotion = false;   // karakteri kod yürütüyor, animasyon yerinde kalsın

        graph = PlayableGraph.Create(model.name + "_Clips");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        var output = AnimationPlayableOutput.Create(graph, "Animation", animator);
        mixer = AnimationMixerPlayable.Create(graph, clipList.Length);
        output.SetSourcePlayable(mixer);

        clips = new AnimationClipPlayable[clipList.Length];
        loops = new bool[clipList.Length];
        weights = new float[clipList.Length];
        for (int i = 0; i < clipList.Length; i++)
        {
            if (clipList[i] == null) continue;
            clips[i] = AnimationClipPlayable.Create(graph, clipList[i]);
            graph.Connect(clips[i], 0, mixer, i);
            loops[i] = loopList == null || i >= loopList.Length || loopList[i];
        }
        Play(FirstValid());
        if (target >= 0) weights[target] = 1f;
        graph.Play();
    }

    // Bir klibin oynama hızı (1 = normal)
    public void SetSpeed(int index, float speed)
    {
        if (Has(index)) clips[index].SetSpeed(speed);
    }

    public bool Has(int index) => clips != null && index >= 0 && index < clips.Length && clips[index].IsValid();

    public void Play(int index)
    {
        if (!Has(index)) index = FirstValid();
        if (index < 0 || index == target) return;
        target = index;
        if (!loops[index]) clips[index].SetTime(0); // bir kez oynayan klip baştan başlasın
    }

    int FirstValid()
    {
        if (clips == null) return -1;
        for (int i = 0; i < clips.Length; i++) if (clips[i].IsValid()) return i;
        return -1;
    }

    void Update()
    {
        if (!graph.IsValid()) return;
        float dt = TimeManager.GameDeltaTime;

        for (int i = 0; i < clips.Length; i++)
        {
            if (!clips[i].IsValid()) continue;
            weights[i] = Mathf.MoveTowards(weights[i], i == target ? 1f : 0f, dt / 0.2f);
            mixer.SetInputWeight(i, weights[i]);

            double length = clips[i].GetAnimationClip().length;
            if (loops[i] && length > 0 && clips[i].GetTime() >= length) clips[i].SetTime(clips[i].GetTime() - length);
        }
        graph.Evaluate(dt);
    }

    // Bazı Mixamo klipleri (örn. Happy Walk) "yerinde" değil, ileri yürüyerek kaydedilmiş: kalça klip boyunca öne gidiyor,
    // klip başa dönünce geri zıplıyordu (köylü tezgahtan dönerken ileri gidip geri ışınlanıyordu).
    // Karakteri zaten kod yürütüyor; bu yüzden kalçanın yatay kayması silinir, yukarı-aşağı sallanması kalır.
    void LateUpdate()
    {
        if (hipsBone == null || hipsBone.parent == null) return;
        Vector3 rest = hipsBone.parent.TransformPoint(hipsRest);
        Vector3 delta = hipsBone.position - rest;
        delta.y = 0f;
        hipsBone.position -= delta;
    }

    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
    }

    // ---- Ortak yardımcılar (hırsız ve köylüler) ----

    public static Transform FindDeep(Transform parent, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    // Modelin şu anki şeklinin en alt ve en üst noktası (dünya Y). İskeletli modellerde Unity'nin
    // hazır sınır kutusu yanlış olabildiği için köşe noktalarından ölçülür.
    public static bool MeasureHeight(GameObject model, out float min, out float max)
    {
        min = float.MaxValue; max = float.MinValue;
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked = new Mesh();
            smr.BakeMesh(baked);
            // BakeMesh'in verdiği noktalar bazen ölçeği zaten içeriyor, bazen içermiyor.
            // Hangisi olduğunu iskeletsiz hâlin boyuyla karşılaştırıp anlıyoruz; yoksa ölçek iki kez uygulanır
            // ve büyük ölçekli prefab'larda (köylüler 1.8) boy yanlış çıkar.
            bool hasScale = false;
            float s = smr.transform.lossyScale.y;
            if (smr.sharedMesh != null && Mathf.Abs(s - 1f) > 0.01f)
            {
                float rest = smr.sharedMesh.bounds.size.magnitude;
                float ratio = rest > 0f ? baked.bounds.size.magnitude / rest : 1f;
                hasScale = Mathf.Abs(ratio - s) < Mathf.Abs(ratio - 1f);
            }
            foreach (var v in baked.vertices)
            {
                Vector3 w = hasScale ? smr.transform.position + smr.transform.rotation * v : smr.transform.TransformPoint(v);
                float y = w.y;
                min = Mathf.Min(min, y); max = Mathf.Max(max, y);
            }
            Destroy(baked);
        }
        foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            if (!mf.sharedMesh.isReadable)
            {
                // Read/Write kapalıysa köşe noktaları okunamaz; sınır kutusuyla yetin
                var r = mf.GetComponent<Renderer>();
                if (r == null) continue;
                min = Mathf.Min(min, r.bounds.min.y); max = Mathf.Max(max, r.bounds.max.y);
                continue;
            }
            foreach (var v in mf.sharedMesh.vertices)
            {
                float y = mf.transform.TransformPoint(v).y;
                min = Mathf.Min(min, y); max = Mathf.Max(max, y);
            }
        }
        return max > min;
    }

    // Renksiz gelen modele dokusunu giydirir (URP'de doku _BaseMap'te, eski shader'larda _MainTex'te)
    public static void ApplyTexture(GameObject model, Texture2D texture)
    {
        if (texture == null) return;
        foreach (var r in model.GetComponentsInChildren<Renderer>())
            foreach (var m in r.materials)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", texture);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            }
    }
}
