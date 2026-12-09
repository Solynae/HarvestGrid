using System;
using System.Collections.Generic;
using UnityEngine;

// Level atlayınca gelen sandığın içinden ne çıkacağı. Kod değiştirmeden Inspector'dan düzenlenir.
// Create > HarvestGrid > Reward Table
[CreateAssetMenu(menuName = "HarvestGrid/Reward Table", fileName = "RewardTable")]
public class RewardTable : ScriptableObject
{
    public enum FullStorageMode
    {
        GiveWhatFits,   // depoya sığanı ver, sığmayanı söyle
        WaitForSpace,   // hepsi sığmıyorsa sandık açılmaz, depoda yer açılınca açılır
        AskPlayer       // oyuncuya sor: "Sığanı al" ya da "Sonra açarım"
    }

    [Serializable]
    public class ItemReward
    {
        public ItemType item;
        public int amount = 3;
    }

    [Serializable]
    public class LevelReward
    {
        public int level = 2;
        public ItemReward[] items;
        public int coins;
    }

    [Tooltip("Depo doluysa ne olsun. AskPlayer: oyuncuya iki seçenekli bir pencere açılır.")]
    public FullStorageMode whenStorageFull = FullStorageMode.AskPlayer;

    [Header("Belirli level'ların ödülü")]
    public LevelReward[] levels;

    [Header("Tabloda olmayan level'lar: rastgele ödül")]
    public ItemType[] randomItems = { ItemType.Wheat, ItemType.Corn, ItemType.Carrot, ItemType.Tomato, ItemType.Strawberry, ItemType.Egg, ItemType.Milk };
    public Vector2Int randomKinds = new Vector2Int(2, 3);    // kaç farklı ürün
    public Vector2Int randomAmount = new Vector2Int(2, 5);   // her üründen kaç adet
    public Vector2Int randomCoins = new Vector2Int(20, 60);

    // Bu level'ın ödülünü çıkarır (tabloda varsa o, yoksa rastgele)
    public List<ItemReward> Roll(int level, out int coins)
    {
        var result = new List<ItemReward>();
        if (levels != null)
            foreach (var l in levels)
                if (l != null && l.level == level)
                {
                    if (l.items != null)
                        foreach (var r in l.items) if (r != null && r.amount > 0) result.Add(new ItemReward { item = r.item, amount = r.amount });
                    coins = l.coins;
                    return result;
                }

        var pool = new List<ItemType>(randomItems);
        int kinds = Mathf.Min(UnityEngine.Random.Range(randomKinds.x, randomKinds.y + 1), pool.Count);
        for (int i = 0; i < kinds; i++)
        {
            int idx = UnityEngine.Random.Range(0, pool.Count);
            result.Add(new ItemReward { item = pool[idx], amount = UnityEngine.Random.Range(randomAmount.x, randomAmount.y + 1) });
            pool.RemoveAt(idx);
        }
        coins = UnityEngine.Random.Range(randomCoins.x, randomCoins.y + 1);
        return result;
    }
}
