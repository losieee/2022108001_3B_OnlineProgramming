using Firebase.Database;
using Newtonsoft.Json;
using PimDeWitte.UnityMainThreadDispatcher;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AuctionManager : MonoBehaviour
{
    FirebaseDatabase database;
    DatabaseReference reference;
    UnityMainThreadDispatcher dispatcher;

    [Header("UI")]
    [SerializeField] Dropdown SaleDropdown;
    [SerializeField] Dropdown BuyDropdown;

    [SerializeField] Text SalePriceText;
    [SerializeField] Text BuyPriceText;
    [SerializeField] Text MainText;

    [SerializeField] string InventorySceneName = "InventoryScene";

    string userKey;

    Dictionary<string, int> inventory =
        new Dictionary<string, int>();

    Dictionary<string, int> marketCounts =
    new Dictionary<string, int>();

    void Start()
    {
        database = FirebaseDatabase.GetInstance(
            "https://shingutest-d42fa-default-rtdb.asia-southeast1.firebasedatabase.app/");

        reference = database.RootReference;

        dispatcher =
            UnityMainThreadDispatcher.Instance();

        userKey =
            PlayerPrefs.GetString("UserKey");

        LoadInventory();
        LoadMarket();

        SaleDropdown.onValueChanged
        .AddListener(delegate
        {
            UpdateSalePrice();
        });

        BuyDropdown.onValueChanged
        .AddListener(delegate
        {
            UpdateBuyPrice();
        });
    }

    void LoadInventory()
    {
        reference
            .Child("UserInfo")
            .Child(userKey)
            .Child("Inventory")
            .GetValueAsync()
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MainText.text =
                            "인벤토리 불러오기 실패";
                    });

                    return;
                }

                DataSnapshot snapshot =
                    task.Result;

                if (snapshot.Value == null)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MainText.text =
                            "인벤토리 없음";
                    });

                    return;
                }

                string inventoryJson =
                    snapshot.Value.ToString();

                inventory =
                    JsonConvert.DeserializeObject
                    <Dictionary<string, int>>
                    (inventoryJson);

                dispatcher.Enqueue(() =>
                {
                    RefreshSaleDropdown();
                });
            });
    }

    public void OnClickSell()
    {
        string itemName =
            GetSelectedItemName();

        string inventoryKey =
            GetInventoryKey(itemName);

        if (!inventory.ContainsKey(inventoryKey))
        {
            MainText.text =
                "아이템이 없습니다.";

            return;
        }

        if (inventory[inventoryKey] <= 0)
        {
            MainText.text =
                "보유한 아이템이 없습니다.";

            return;
        }

        inventory[inventoryKey]--;

        string inventoryJson =
            JsonConvert.SerializeObject(inventory);

        MarketData marketData =
            new MarketData(
                userKey,
                itemName,
                GetItemPrice(itemName));

        string marketJson =
            JsonUtility.ToJson(marketData);

        DatabaseReference marketRef =
            reference
            .Child("Market")
            .Push();

        marketRef
            .SetRawJsonValueAsync(marketJson)
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MainText.text =
                            "판매 등록 실패";
                    });

                    return;
                }

                reference
                    .Child("UserInfo")
                    .Child(userKey)
                    .Child("Inventory")
                    .SetValueAsync(inventoryJson)
                    .ContinueWith(saveTask =>
                    {
                        if (saveTask.IsFaulted)
                        {
                            dispatcher.Enqueue(() =>
                            {
                                MainText.text =
                                    "인벤토리 저장 실패";
                            });

                            return;
                        }

                        dispatcher.Enqueue(() =>
                        {
                            RefreshSaleDropdown();

                            MainText.text =
                                itemName +
                                " 판매하였습니다!";
                        });
                    });
            });
    }

    public void OnClickBuy()
    {
        string itemName =
            GetSelectedBuyItemName();

        reference
            .Child("Market")
            .GetValueAsync()
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MainText.text =
                            "거래소 조회 실패";
                    });

                    return;
                }

                DataSnapshot marketSnapshot =
                    task.Result;

                DataSnapshot targetMarketItem =
                    null;

                string sellerKey = "";
                int price = 0;

                foreach (DataSnapshot marketItem
                    in marketSnapshot.Children)
                {
                    string marketItemName =
                        marketItem
                        .Child("ItemName")
                        .Value
                        .ToString();

                    if (marketItemName == itemName)
                    {
                        targetMarketItem =
                            marketItem;

                        sellerKey =
                            marketItem
                            .Child("SellerKey")
                            .Value
                            .ToString();

                        price =
                            int.Parse(
                                marketItem
                                .Child("Price")
                                .Value
                                .ToString());

                        break;
                    }
                }

                if (targetMarketItem == null)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MainText.text =
                            "매물이 없습니다.";
                    });

                    return;
                }

                reference
                    .Child("UserInfo")
                    .Child(userKey)
                    .GetValueAsync()
                    .ContinueWith(userTask =>
                    {
                        DataSnapshot userSnapshot =
                            userTask.Result;

                        int currentCoin =
                            int.Parse(
                                userSnapshot
                                .Child("Coin")
                                .Value
                                .ToString());

                        if (currentCoin < price)
                        {
                            dispatcher.Enqueue(() =>
                            {
                                MainText.text =
                                    "코인이 부족합니다.";
                            });

                            return;
                        }

                        string inventoryJson =
                            userSnapshot
                            .Child("Inventory")
                            .Value
                            .ToString();

                        Dictionary<string, int>
                            buyerInventory =
                            JsonConvert.DeserializeObject
                            <Dictionary<string, int>>
                            (inventoryJson);

                        string inventoryKey =
                            GetInventoryKey(itemName);

                        if (!buyerInventory.ContainsKey(
                            inventoryKey))
                        {
                            buyerInventory[inventoryKey] = 0;
                        }

                        buyerInventory[inventoryKey]++;

                        string newInventoryJson =
                            JsonConvert.SerializeObject(
                                buyerInventory);

                        Dictionary<string, object>
                            buyerUpdate =
                            new Dictionary<string, object>();

                        buyerUpdate["Coin"] =
                            currentCoin - price;

                        buyerUpdate["Inventory"] =
                            newInventoryJson;

                        reference
                            .Child("UserInfo")
                            .Child(userKey)
                            .UpdateChildrenAsync(
                                buyerUpdate)
                            .ContinueWith(saveTask =>
                            {
                                reference
                                    .Child("UserInfo")
                                    .Child(sellerKey)
                                    .Child("Coin")
                                    .GetValueAsync()
                                    .ContinueWith(
                                        sellerTask =>
                                        {
                                            int sellerCoin =
                                            int.Parse(
                                                sellerTask
                                                .Result
                                                .Value
                                                .ToString());

                                            reference
                                            .Child("UserInfo")
                                            .Child(sellerKey)
                                            .Child("Coin")
                                            .SetValueAsync(
                                                sellerCoin + price)
                                            .ContinueWith(
                                                coinTask =>
                                            {
                                                reference
                                                .Child("Market")
                                                .Child(
                                                    targetMarketItem.Key)
                                                .RemoveValueAsync()
                                                .ContinueWith(
                                                    removeTask =>
                                                {
                                                    dispatcher.Enqueue(
                                                    () =>
                                                {
                                                    MainText.text =
                                                    itemName +
                                                    " 구매하였습니다!";

                                                    LoadInventory();
                                                    LoadMarket();
                                                });
                                                });
                                            });
                                        });
                            });
                    });
            });
    }

    void RefreshSaleDropdown()
    {
        SaleDropdown.ClearOptions();

        List<string> options =
            new List<string>();

        int antidoteCount =
            GetInventoryCount("Antidote_Count");

        int brushCount =
            GetInventoryCount("Brush_Count");

        int gunCount =
            GetInventoryCount("Gun_Count");

        options.Add(
            "Antidote (" +
            antidoteCount +
            "개 보유)");

        options.Add(
            "Brush (" +
            brushCount +
            "개 보유)");

        options.Add(
            "Gun (" +
            gunCount +
            "개 보유)");

        SaleDropdown.AddOptions(options);

        UpdateSalePrice();
    }

    int GetInventoryCount(string key)
    {
        if (inventory.ContainsKey(key))
        {
            return inventory[key];
        }

        return 0;
    }

    void UpdateSalePrice()
    {
        switch (SaleDropdown.value)
        {
            case 0:
                SalePriceText.text =
                    "가격 : 100";
                break;

            case 1:
                SalePriceText.text =
                    "가격 : 500";
                break;

            case 2:
                SalePriceText.text =
                    "가격 : 300";
                break;
        }
    }

    string GetSelectedItemName()
    {
        switch (SaleDropdown.value)
        {
            case 0:
                return "Antidote";

            case 1:
                return "Brush";

            case 2:
                return "Gun";
        }

        return "";
    }

    string GetInventoryKey(string itemName)
    {
        switch (itemName)
        {
            case "Antidote":
                return "Antidote_Count";

            case "Brush":
                return "Brush_Count";

            case "Gun":
                return "Gun_Count";
        }

        return "";
    }
    int GetItemPrice(string itemName)
    {
        switch (itemName)
        {
            case "Antidote":
                return 100;

            case "Brush":
                return 500;

            case "Gun":
                return 300;
        }

        return 0;
    }

    void LoadMarket()
    {
        reference
            .Child("Market")
            .GetValueAsync()
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    return;
                }

                marketCounts.Clear();

                marketCounts["Antidote"] = 0;
                marketCounts["Brush"] = 0;
                marketCounts["Gun"] = 0;

                DataSnapshot snapshot =
                    task.Result;

                foreach (DataSnapshot marketItem
                    in snapshot.Children)
                {
                    string itemName =
                        marketItem
                        .Child("ItemName")
                        .Value
                        .ToString();

                    if (marketCounts.ContainsKey(itemName))
                    {
                        marketCounts[itemName]++;
                    }
                }

                dispatcher.Enqueue(() =>
                {
                    RefreshBuyDropdown();
                });
            });
    }

    void RefreshBuyDropdown()
    {
        BuyDropdown.ClearOptions();

        List<string> options =
            new List<string>();

        options.Add(
            "Antidote (매물 "
            + marketCounts["Antidote"]
            + "개)");

        options.Add(
            "Brush (매물 "
            + marketCounts["Brush"]
            + "개)");

        options.Add(
            "Gun (매물 "
            + marketCounts["Gun"]
            + "개)");

        BuyDropdown.AddOptions(options);

        UpdateBuyPrice();
    }

    void UpdateBuyPrice()
    {
        switch (BuyDropdown.value)
        {
            case 0:
                BuyPriceText.text =
                    "가격 : 100";
                break;

            case 1:
                BuyPriceText.text =
                    "가격 : 500";
                break;

            case 2:
                BuyPriceText.text =
                    "가격 : 300";
                break;
        }
    }

    string GetSelectedBuyItemName()
    {
        switch (BuyDropdown.value)
        {
            case 0:
                return "Antidote";

            case 1:
                return "Brush";

            case 2:
                return "Gun";
        }

        return "";
    }

    public void OnClickBackToInventory()
    {
        SceneManager.LoadScene(InventorySceneName);
    }
}