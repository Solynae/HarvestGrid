using System;
using UnityEngine;

// Ekinin büyüme aşamaları. Sıra: Seed -> Sprout -> Young -> Mature
public enum CropStage { Seed, Sprout, Young, Mature }

// Bir parseldeki ekinin büyümesini yönetir (basit durum makinesi).
// FarmPlot ile aynı objede durur. FarmPlot ekimde StartGrowing'i çağırır,
// ekin olgunlaşınca OnMatured olayı ile FarmPlot'a haber verilir.
[RequireComponent(typeof(FarmPlot))]
public class CropGrowthFSM : MonoBehaviour
{
    // Ekin olgunlaşınca yayınlanır. Sadece aynı objedeki FarmPlot dinler.
    public event Action OnMatured;

    [Header("Durum (sadece izlemek için)")]
    [SerializeField] private CropData crop;
    [SerializeField] private CropStage stage;
    [SerializeField] private float stageTimer;   // Bu aşamada biriken büyüme (oyun saniyesi)
    [SerializeField] private bool isFertilized;

    [Header("Genç aşama")]
    [Tooltip("Young aşamasında olgun model bu oranda küçük gösterilir.")]
    [Range(0.1f, 1f)] [SerializeField] private float youngModelScale = 0.6f;

    private GameObject currentModel;
    private Renderer plotRenderer;

    public CropData Crop => crop;
    public CropStage Stage => stage;
    public bool IsFertilized => isFertilized;
    public float StageTimer => stageTimer; // kayıt için
    public bool IsGrowing => crop != null && stage != CropStage.Mature;

    // Büyüme süresi 3 geçişe (Seed->Sprout->Young->Mature) eşit bölünür.
    // Geçiş sayısı = son aşamanın numarası (Mature = 3).
    private float StageDuration => crop.totalGrowSeconds / (int)CropStage.Mature;

    private void Awake()
    {
        plotRenderer = GetComponentInChildren<Renderer>();
    }

    private void Update()
    {
        if (!IsGrowing) return;

        // Büyüme hızı = oyun zamanı x hava çarpanı x gübre çarpanı
        stageTimer += TimeManager.GameDeltaTime * GetGrowthMultiplier();

        if (stageTimer >= StageDuration)
        {
            stageTimer -= StageDuration; // artan süre bir sonraki aşamaya geçer
            SetStage(stage + 1);
        }
    }

    // Ekim yapılınca FarmPlot çağırır
    public void StartGrowing(CropData data)
    {
        crop = data;
        stageTimer = 0f;
        isFertilized = false;
        SetStage(CropStage.Seed);
    }

    // Gübre verilince çağrılır. Ekin bitene kadar etkisi sürer.
    public void ApplyFertilizer()
    {
        isFertilized = true;
    }

    // Kayıt yüklenince çağrılır: ekini kaydedilen aşamada ve süredeyle geri koyar.
    // Mature aşamasına konursa OnMatured yayınlanır, FarmPlot parseli Ready yapar.
    public void Restore(CropData data, CropStage savedStage, float savedTimer, bool fertilized)
    {
        crop = data;
        stageTimer = savedTimer;
        isFertilized = fertilized;
        SetStage(savedStage);
    }

    // Hasattan sonra parseli temizler
    public void Clear()
    {
        crop = null;
        stageTimer = 0f;
        isFertilized = false;
        DestroyModel();
    }

    // Olgunlaşmaya kalan süre (oyun saniyesi, çarpanlar hariç). Etiket ve kayıt (PR 4) için.
    public float GetRemainingSeconds()
    {
        if (!IsGrowing) return 0f;
        int stagesLeft = (int)CropStage.Mature - (int)stage;
        return stagesLeft * StageDuration - stageTimer;
    }

    // Hava ve gübre çarpanlarını birleştirir. Değerler BalanceSettings'te.
    private float GetGrowthMultiplier()
    {
        float multiplier = 1f;

        // Sandbox sahnesinde WeatherSystem yoksa hava etkisi olmaz
        if (WeatherSystem.Instance != null)
            multiplier *= WeatherSystem.Instance.GrowthMultiplier;

        if (isFertilized)
            multiplier *= BalanceSettings.Instance.fertilizerGrowthMultiplier;

        return multiplier;
    }

    private void SetStage(CropStage newStage)
    {
        stage = newStage;
        ShowModel();

        if (stage == CropStage.Mature)
            OnMatured?.Invoke();
    }

    // ---------- Görünüm ----------

    // Aşamanın modelini parselin üstüne koyar
    private void ShowModel()
    {
        DestroyModel();

        GameObject prefab = GetStagePrefab();

        // Model parselin üst yüzeyine oturur
        Vector3 position = transform.position;
        if (plotRenderer != null) position.y = plotRenderer.bounds.max.y;

        if (prefab != null)
        {
            // Parselin altına değil, parselin ebeveynine koyuyoruz:
            // parselin ölçeği yassı (y = 0.1) olduğu için altına konan model de ezilirdi.
            currentModel = Instantiate(prefab, position, Quaternion.identity, transform.parent);

            // Genç aşamada olgun model küçük gösterilir
            if (stage == CropStage.Young)
                currentModel.transform.localScale *= youngModelScale;
        }
        else
        {
            // Model atanmamışsa greybox küp göster (asset'ler gelene kadar)
            currentModel = CreateGreyboxModel(position);
        }
    }

    private GameObject GetStagePrefab()
    {
        switch (stage)
        {
            case CropStage.Seed:   return crop.seedPrefab;
            case CropStage.Sprout: return crop.sproutPrefab;
            default:               return crop.maturePrefab; // Young ve Mature aynı model
        }
    }

    // Aşama ilerledikçe uzayan küçük bir küp
    private GameObject CreateGreyboxModel(Vector3 position)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(cube.GetComponent<Collider>()); // tıklamayı parselden çalmasın

        float height = 0.15f * ((int)stage + 1);
        cube.transform.SetParent(transform.parent);
        cube.transform.localScale = new Vector3(0.3f, height, 0.3f);
        cube.transform.position = position + Vector3.up * (height * 0.5f);
        return cube;
    }

    private void DestroyModel()
    {
        if (currentModel != null) Destroy(currentModel);
        currentModel = null;
    }

    private void OnDestroy()
    {
        DestroyModel();
    }
}
