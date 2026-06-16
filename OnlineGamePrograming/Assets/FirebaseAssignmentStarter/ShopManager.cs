using Firebase.Database;
using Newtonsoft.Json;
using PimDeWitte.UnityMainThreadDispatcher;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    FirebaseDatabase database;
    DatabaseReference reference;
    UnityMainThreadDispatcher dispatcher;

    [Header("Firebase")]
    [SerializeField] string databaseUrl = "https://shingutest-d42fa-default-rtdb.asia-southeast1.firebasedatabase.app/";

    [Header("UI")]
    [SerializeField] Text CoinText;
    [SerializeField] Text MessageText;
    [SerializeField] string NextSceneName = "InventoryScene";
    

    string userKey;
    int currentCoin;
    Dictionary<string, int> inventory = new Dictionary<string, int>();
    Dictionary<string, bool> unitList = new Dictionary<string, bool>();

    void Start()
    {
        database = FirebaseDatabase.GetInstance("https://shingutest-d42fa-default-rtdb.asia-southeast1.firebasedatabase.app/");
        reference = database.RootReference;
        dispatcher = UnityMainThreadDispatcher.Instance();

        

        userKey = PlayerPrefs.GetString("UserKey");

        

        if (string.IsNullOrEmpty(userKey))
        {
            MessageText.text = "로그인 정보가 없습니다.";
            return;
        }

        LoadUserData();
    }


    public void LoadUserData()
    {
        userKey = PlayerPrefs.GetString("UserKey");

        reference
            .Child("UserInfo")
            .Child(userKey)
            .GetValueAsync()
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MessageText.text = "유저 정보 불러오기 실패";
                    });
                    return;
                }

                DataSnapshot snapshot = task.Result;

                currentCoin = int.Parse(snapshot.Child("Coin").Value.ToString());

                string inventoryJson = snapshot.Child("Inventory").Value.ToString();
                inventory = JsonConvert.DeserializeObject<Dictionary<string, int>>(inventoryJson);

                string unitJson = snapshot.Child("UnitList").Value.ToString();
                unitList = JsonConvert.DeserializeObject<Dictionary<string, bool>>(unitJson);

                dispatcher.Enqueue(() =>
                {
                    RefreshUI();
                    MessageText.text = "유저 정보 불러오기 완료";
                });
            });
    }

    void RefreshUI()
    {
        CoinText.text = "Coin : " + currentCoin;
    }

    public void OnClickBuyAntidote()
    {
        BuyItem("Antidote_Count", 100);
    }

    public void OnClickBuyCleaningbrush()
    {
        BuyItem("Brush_Count", 500);
    }

    public void OnClickBuyGun()
    {
        BuyItem("Gun_Count", 300);
    }

    void BuyItem(string itemName, int price)
    {
        if (currentCoin < price)
        {
            MessageText.text = "코인이 부족합니다.";
            return;
        }

        currentCoin -= price;

        if (inventory.ContainsKey(itemName))
        {
            inventory[itemName]++;
        }
        else
        {
            inventory[itemName] = 1;
        }

        SaveUserData(itemName);
    }

    void SaveUserData(string boughtItemName)
    {
        string inventoryJson = JsonConvert.SerializeObject(inventory);

        Dictionary<string, object> updateData = new Dictionary<string, object>();
        updateData["Coin"] = currentCoin;
        updateData["Inventory"] = inventoryJson;

        reference
            .Child("UserInfo")
            .Child(userKey)
            .UpdateChildrenAsync(updateData)
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MessageText.text = "구매 저장 실패";
                    });
                    return;
                }

                dispatcher.Enqueue(() =>
                {
                    RefreshUI();
                    MessageText.text = boughtItemName + " 를 구매 하였습니다. ";
                });
            });
    }
    public void LoadInventory()
    {
        Debug.Log("LoadInventory 호출됨");
        Debug.Log("씬 이름 : " + NextSceneName);
        SceneManager.LoadScene(NextSceneName);
        
    }

    public void OnClickBuyUnit2()
    {
        BuyUnit("Unit2", 50);
    }

    public void OnClickBuyUnit3()
    {
        BuyUnit("Unit3", 100);
    }

    void BuyUnit(string unitName, int price)
    {
        if (!unitList.ContainsKey(unitName))
        {
            MessageText.text = "존재하지 않는 유닛입니다.";
            return;
        }

        if (unitList[unitName])
        {
            MessageText.text = "이미 보유한 유닛입니다.";
            return;
        }

        if (currentCoin < price)
        {
            MessageText.text = "코인이 부족합니다.";
            return;
        }

        currentCoin -= price;
        unitList[unitName] = true;

        SaveUnitData(unitName);
    }

    void SaveUnitData(string boughtUnitName)
    {
        string unitJson = JsonConvert.SerializeObject(unitList);

        Dictionary<string, object> updateData =
            new Dictionary<string, object>();

        updateData["Coin"] = currentCoin;
        updateData["UnitList"] = unitJson;

        reference
            .Child("UserInfo")
            .Child(userKey)
            .UpdateChildrenAsync(updateData)
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MessageText.text = "유닛 구매 저장 실패";
                    });

                    return;
                }

                dispatcher.Enqueue(() =>
                {
                    RefreshUI();
                    MessageText.text = boughtUnitName + " 구매 완료";
                });
            });
    }
}
