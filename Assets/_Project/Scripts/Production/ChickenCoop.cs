// Kümes: buğday -> yumurta. Tüm sayılar BalanceSettings'ten okunur.
public class ChickenCoop : ProductionBuilding
{
    public override ItemType? InputItem => ItemType.Wheat;
    public override int InputAmount => BalanceSettings.Instance.coopWheatInput;

    protected override int XpOnStart => BalanceSettings.Instance.animalFeedXP;
    protected override string BuildingName => "Kümes";
    protected override float Seconds => BalanceSettings.Instance.coopSeconds;
    protected override ItemType OutputItem => ItemType.Egg;
    protected override int OutputAmount => BalanceSettings.Instance.coopEggOutput;
    protected override string InputText => $"{InputAmount} {GetItemName(ItemType.Wheat)}";
    protected override SfxId ReadySound => SfxId.ChickenCluck;

    protected override bool TryTakeInput() => TryTakeItem(ItemType.Wheat, InputAmount);
}
