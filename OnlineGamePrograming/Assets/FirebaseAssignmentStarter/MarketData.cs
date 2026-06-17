[System.Serializable]
public class MarketData
{
    public string SellerKey;
    public string ItemName;
    public int Price;

    public MarketData()
    {

    }

    public MarketData(string sellerKey, string itemName, int price)
    {
        SellerKey = sellerKey;
        ItemName = itemName;
        Price = price;
    }
}