using System.Collections.Generic;

// Tek bir siparişin verisi. RequestBubble bunu okuyup ürün ikonlarını ve süre çubuğunu gösterir.
public class Order
{
    public OrderProfile profile;
    public List<ItemType> items = new List<ItemType>();
    public List<int> amounts = new List<int>();
    public float timeLeft;

    public float TimeLeft01 => profile.timeLimit > 0 ? timeLeft / profile.timeLimit : 0f;
}
