using Firebase.Database;
using Newtonsoft.Json;
using PimDeWitte.UnityMainThreadDispatcher;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class InventoryManager : MonoBehaviour
{
    FirebaseDatabase database;
    DatabaseReference reference;
    UnityMainThreadDispatcher dispatcher;

    [Header("Firebase")]
    [SerializeField] string databaseUrl = "https://shingutest-d42fa-default-rtdb.asia-southeast1.firebasedatabase.app/";

    [Header("UI")]
    [SerializeField] Text AntidoteCountText;
    [SerializeField] Text CleaningBrushCountText;
    [SerializeField] Text GunCountText;
    [SerializeField] Text MessageText;

    string userKey;
    Dictionary<string, int> inventory = new Dictionary<string, int>();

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

        LoadInventory();
    }

    public void Load()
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

        LoadInventory();
    }

    public void LoadInventory()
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
                        MessageText.text = "인벤토리 불러오기 실패";
                    });
                    return;
                }
                if (task.IsCompleted)
                {
                    DataSnapshot snapshot = task.Result;

                    if (snapshot.Value == null)
                    {
                        dispatcher.Enqueue(() =>
                        {
                            MessageText.text = "인벤토리 데이터가 없습니다.";
                        });
                        return;
                    }

                    string inventoryJson = snapshot.Value.ToString();
                    inventory = JsonConvert.DeserializeObject<Dictionary<string, int>>(inventoryJson);

                    dispatcher.Enqueue(() =>
                    {
                        RefreshUI();
                        MessageText.text = "인벤토리 불러오기 완료";
                    });
                }
            });
    }

    void RefreshUI()
    {
        AntidoteCountText.text = "antidote : " + GetItemCount("Antidote_Count");
        CleaningBrushCountText.text = "cleaning brush : " + GetItemCount("Brush_Count");
        GunCountText.text = "Gun : " + GetItemCount("Gun_Count");
    }

    int GetItemCount(string itemName)
    {
        if (inventory.ContainsKey(itemName))
        {
            return inventory[itemName];
        }

        return 0;
    }

    public void OnClickUseAntidote()
    {
        UseItem("Antidote_Count", "Antidote");
    }

    public void OnClickUseCleaningbrush()
    {
        UseItem("Brush_Count", "Cleaning Brush");
    }

    public void OnClickUseGun()
    {
        UseItem("Gun_Count", "Gun");
    }
    void UseItem(string itemKey, string displayName)
    {
        if (!inventory.ContainsKey(itemKey))
        {
            MessageText.text = displayName + " 아이템이 구매가 필요합니다.";
            return;
        }

        if (inventory[itemKey] <= 0)
        {
            MessageText.text = displayName + " 아이템이 부족합니다.";
            return;
        }

        inventory[itemKey]--;

        SaveInventory(displayName);
    }

    void SaveInventory(string usedItemName)
    {
        string inventoryJson = JsonConvert.SerializeObject(inventory);

        reference
            .Child("UserInfo")
            .Child(userKey)
            .Child("Inventory")
            .SetValueAsync(inventoryJson)
            .ContinueWith(task =>
            {
                if (task.IsFaulted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        MessageText.text = "인벤토리 저장 실패";
                    });
                    return;
                }
                if (task.IsCompleted)
                {
                    dispatcher.Enqueue(() =>
                    {
                        RefreshUI();
                        MessageText.text = usedItemName + " 를 사용하였습니다!";
                    });
                }
            });
    }
    public void OnClickGameResult()
    {
        SceneManager.LoadScene("GameResultScene");
    }

    public void OnClickShop()
    {
        SceneManager.LoadScene("ShopScene");
    }

    public void OnClickAuction()
    {
        SceneManager.LoadScene("AuctionScene");
    }
}
