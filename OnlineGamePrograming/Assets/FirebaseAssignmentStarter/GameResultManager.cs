using Firebase.Database;
using PimDeWitte.UnityMainThreadDispatcher;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameResultManager : MonoBehaviour
{
    FirebaseDatabase database;
    DatabaseReference reference;
    UnityMainThreadDispatcher dispatcher;

    [Header("Firebase")]
    [SerializeField]
    string databaseUrl =
        "https://shingutest-d42fa-default-rtdb.asia-southeast1.firebasedatabase.app/";

    [Header("UI")]
    [SerializeField] Text ScoreText;
    [SerializeField] Text BestScoreText;
    [SerializeField] Text RewardText;
    [SerializeField] Text MessageText;
    [SerializeField] Button SaveButton;

    [Header("Scene")]
    [SerializeField] string InventorySceneName = "InventoryScene";

    string userKey;

    int currentCoin;
    int currentBestScore;

    int gameScore;

    int basicReward = 200;
    int bonusReward = 300;
    int totalReward;

    bool isNewRecord;
    bool rewardClaimed = false;

    void Start()
    {
        database = FirebaseDatabase.GetInstance(databaseUrl);
        reference = database.RootReference;
        dispatcher = UnityMainThreadDispatcher.Instance();

        userKey = PlayerPrefs.GetString("UserKey");

        if (string.IsNullOrEmpty(userKey))
        {
            MessageText.text = "로그인 정보가 없습니다.";
            return;
        }

        // 랜덤 점수 생성
        gameScore = Random.Range(500, 3001);

        LoadUserData();
    }

    void LoadUserData()
    {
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

                currentCoin =
                    int.Parse(snapshot.Child("Coin").Value.ToString());

                currentBestScore =
                    int.Parse(snapshot.Child("Score").Value.ToString());

                isNewRecord = gameScore > currentBestScore;

                if (isNewRecord)
                {
                    totalReward = basicReward + bonusReward;
                }
                else
                {
                    totalReward = basicReward;
                }

                dispatcher.Enqueue(() =>
                {
                    RefreshUI();
                });
            });
    }

    void RefreshUI()
    {
        ScoreText.text =
            "획득 점수 : " + gameScore;

        BestScoreText.text =
            "현재 최고 점수 : " + currentBestScore;

        RewardText.text =
            "획득 코인 : " + totalReward;

        if (isNewRecord)
        {
            MessageText.text =
                "신기록 달성! 보너스 코인 지급!";
        }
        else
        {
            MessageText.text =
                "기본 보상 지급";
        }
    }

    public void OnClickSaveResult()
    {

        if (rewardClaimed)
        {
            MessageText.text = "이미 받은 보상입니다!";
            return;
        }

        int newCoin = currentCoin + totalReward;

        int newBestScore = currentBestScore;

        if (gameScore > currentBestScore)
        {
            newBestScore = gameScore;
        }

        Dictionary<string, object> updateData =
            new Dictionary<string, object>();

        updateData["Coin"] = newCoin;
        updateData["Score"] = newBestScore;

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
                        MessageText.text =
                            "결과 저장 실패";
                    });

                    return;
                }

                dispatcher.Enqueue(() =>
                {
                    currentCoin = newCoin;
                    currentBestScore = newBestScore;

                    rewardClaimed = true;

                    SaveButton.interactable = false;

                    MessageText.text =
                        "결과 저장 완료!";
                });
            });
    }

    public void OnClickBackToInventory()
    {
        SceneManager.LoadScene(InventorySceneName);
    }
}