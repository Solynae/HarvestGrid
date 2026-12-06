// Kümes: buğday -> yumurta. Tüm sayılar BalanceSettings'ten okunur.
public class ChickenCoop : ProductionBuilding
{
    protected override int XpOnStart => BalanceSettings.Instance.animalFeedXP;
    protected override string BuildingName => "Kümes";
    protected override float Seconds => BalanceSettings.Instance.coopSeconds;
    protected override ItemType OutputItem => ItemType.Egg;
    protected override int OutputAmount => BalanceSettings.Instance.coopEggOutput;
    protected override string InputText => $"{BalanceSettings.Instance.coopWheatInput} {GetItemName(ItemType.Wheat)}";
    protected override SfxId ReadySound => SfxId.ChickenCluck;

    protected override bool TryTakeInput() =>
        TryTakeItem(ItemType.Wheat, BalanceSettings.Instance.coopWheatInput);
}
