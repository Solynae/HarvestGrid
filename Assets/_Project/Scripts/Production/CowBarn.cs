// Ahır: mısır -> süt. Tüm sayılar BalanceSettings'ten okunur.
public class CowBarn : ProductionBuilding
{
    protected override int XpOnStart => BalanceSettings.Instance.animalFeedXP;
    protected override string BuildingName => "Ahır";
    protected override float Seconds => BalanceSettings.Instance.barnSeconds;
    protected override ItemType OutputItem => ItemType.Milk;
    protected override int OutputAmount => BalanceSettings.Instance.barnMilkOutput;
    protected override string InputText => $"{BalanceSettings.Instance.barnCornInput} {GetItemName(ItemType.Corn)}";
    protected override SfxId ReadySound => SfxId.CowMoo;

    protected override bool TryTakeInput() =>
        TryTakeItem(ItemType.Corn, BalanceSettings.Instance.barnCornInput);
}
