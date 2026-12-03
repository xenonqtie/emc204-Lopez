using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("HUD Elements")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI lapText;
    [SerializeField] private Slider nitrousSlider;

    [Header("Finish Screen")]
    [SerializeField] private GameObject finishPanel;
    [SerializeField] private TextMeshProUGUI summaryText;
    [SerializeField] private TextMeshProUGUI leaderboardText;

    private CarThrust activeCar;

    private void Start()
    {
        if (finishPanel != null) finishPanel.SetActive(false);
    }

    public void SetActiveCar(CarThrust car) => activeCar = car;

    public void UpdateTimer(float time)
    {
        if (timerText != null)
            timerText.text = GameManager.FormatTime(time);
    }

    public void UpdateLap(int currentLap, int totalLaps)
    {
        if (lapText != null)
            lapText.text = $"LAP {currentLap}/{totalLaps}";
    }

    private void Update()
    {
        if (activeCar == null) return;

        if (speedText != null)
            speedText.text = $"{Mathf.RoundToInt(activeCar.CurrentSpeedKmh)} KM/H";
    }

    public void ShowFinishScreen(string carUsed, float totalTime, float bestLap, List<string> leaderboard)
    {
        if (finishPanel != null) finishPanel.SetActive(true);

        if (summaryText != null)
        {
            summaryText.text = $"Car: {carUsed}\nTotal Time: {GameManager.FormatTime(totalTime)}\nBest Lap: {GameManager.FormatTime(bestLap)}";
        }

        if (leaderboardText != null)
        {
            leaderboardText.text = string.Join("\n", leaderboard);
        }
    }
}