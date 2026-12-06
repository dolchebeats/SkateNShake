using TMPro;
using UnityEngine;

public class StatsMenuManager : MonoBehaviour 
{
    [SerializeField] TMP_Text statsText;

    // OnEnable instead of Awake: Awake only runs the first time the panel opens, so the numbers
    // went stale after buying something in the shop and reopening Stats.
    void OnEnable() {
        statsText.text =
            "Level: " + SaveManager.saveData.level +
            "\nHigh Score: " + SaveManager.saveData.highScore +
            "\nTotal Score: " + SaveManager.saveData.totalScore +
            "\nCoins: " + SaveManager.saveData.coins +
            "\nTotal Wealth: " + SaveManager.saveData.totalWealth +
            "\nShop Items Owned: " + SaveManager.saveData.ownedItems.Count +
            "\nLongest Distance: " + SaveManager.saveData.longestDistance + "m" +
            "\nTotal Distance: " + SaveManager.saveData.totalDistance + "m" +
            "\nTricks Done: " + SaveManager.saveData.tricksDone +
            "\nTime Played: " + SunClock.Format(SaveManager.saveData.timePlayed);
    }
}
