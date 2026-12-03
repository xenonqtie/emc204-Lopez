using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Serializable]
    public struct CarPreset
    {
        public string carName;
        public CarThrust carPrefab;
        public float engineForce;
        public float tireGrip;
        public float maxSteerAngle;
        public float airDrag;
        public CarThrust.DriveType driveType;
    }

    [Header("Circuit & Lap Rules")]
    [SerializeField] private int totalLaps = 3;
    [SerializeField] private int totalCheckpoints = 1;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private CarPreset[] carPresets = new CarPreset[3];

    [Header("References")]
    [SerializeField] private UIManager uiManager;
    [SerializeField] private string mainMenuSceneName = "Main Menu";

    private CarThrust spawnedCar;
    private Rigidbody carRb;
    private CarPreset activePreset;

    private int currentLap = 1;
    private int nextCheckpointIndex = 0;
    private Transform lastCheckpointTransform;

    private float totalElapsedTime;
    private float currentLapTime;
    private float bestLapTime = float.MaxValue;
    private bool isRacing;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        SpawnSelectedCar();
        currentLap = 1;
        nextCheckpointIndex = 0;
        lastCheckpointTransform = spawnPoint;
        totalElapsedTime = 0f;
        currentLapTime = 0f;
        bestLapTime = float.MaxValue;
        isRacing = true;

        uiManager.UpdateLap(currentLap, totalLaps);
    }

    private void Update()
    {
        if (!isRacing) return;

        totalElapsedTime += Time.deltaTime;
        currentLapTime += Time.deltaTime;
        uiManager.UpdateTimer(totalElapsedTime);
    }

    private void SpawnSelectedCar()
    {
        int index = Mathf.Clamp(GameData.SelectedCarIndex, 0, carPresets.Length - 1);
        activePreset = carPresets[index];

        spawnedCar = Instantiate(activePreset.carPrefab, spawnPoint.position, spawnPoint.rotation);
        carRb = spawnedCar.GetComponent<Rigidbody>();
        carRb.linearDamping = 0f;
        carRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        spawnedCar.ApplyCarSettings(
            activePreset.engineForce,
            activePreset.tireGrip,
            activePreset.maxSteerAngle,
            activePreset.driveType,
            activePreset.airDrag > 0f ? activePreset.airDrag : 0.45f
        );

        uiManager.SetActiveCar(spawnedCar);
    }

    public void ReachCheckpoint(int index, Transform checkpointTransform)
    {
        if (!isRacing) return;

        if (index == nextCheckpointIndex)
        {
            nextCheckpointIndex++;
            lastCheckpointTransform = checkpointTransform;
        }
    }

    public void CrossFinishLine()
    {
        if (!isRacing) return;
        if (nextCheckpointIndex < totalCheckpoints) return;

        if (currentLapTime < bestLapTime)
        {
            bestLapTime = currentLapTime;
        }

        if (currentLap >= totalLaps)
        {
            CompleteRace();
        }
        else
        {
            currentLap++;
            currentLapTime = 0f;
            nextCheckpointIndex = 0;
            lastCheckpointTransform = spawnPoint;
            uiManager.UpdateLap(currentLap, totalLaps);
        }
    }

    public void RespawnAtLastCheckpoint()
    {
        if (!isRacing || spawnedCar == null) return;

        Transform target = lastCheckpointTransform != null ? lastCheckpointTransform : spawnPoint;
        carRb.linearVelocity = Vector3.zero;
        carRb.angularVelocity = Vector3.zero;

        Vector3 safePos = target.position + Vector3.up * 0.75f;
        spawnedCar.transform.SetPositionAndRotation(safePos, target.rotation);
    }

    private void CompleteRace()
    {
        isRacing = false;
        spawnedCar.LockControlsAfterFinish();

        List<string> leaderboard = SaveAndGetHighScores(activePreset.carName, totalElapsedTime, bestLapTime);
        uiManager.ShowFinishScreen(activePreset.carName, totalElapsedTime, bestLapTime, leaderboard);
    }

    private List<string> SaveAndGetHighScores(string carName, float totalTime, float bestLap)
    {
        List<(float total, float best, string car)> scores = new List<(float, float, string)>();

        for (int i = 0; i < 3; i++)
        {
            if (PlayerPrefs.HasKey($"HighScore_Total_{i}"))
            {
                scores.Add((
                    PlayerPrefs.GetFloat($"HighScore_Total_{i}"),
                    PlayerPrefs.GetFloat($"HighScore_BestLap_{i}"),
                    PlayerPrefs.GetString($"HighScore_Car_{i}")
                ));
            }
        }

        scores.Add((totalTime, bestLap, carName));
        scores = scores.OrderBy(s => s.total).Take(3).ToList();

        List<string> formatted = new List<string>();
        for (int i = 0; i < scores.Count; i++)
        {
            PlayerPrefs.SetFloat($"HighScore_Total_{i}", scores[i].total);
            PlayerPrefs.SetFloat($"HighScore_BestLap_{i}", scores[i].best);
            PlayerPrefs.SetString($"HighScore_Car_{i}", scores[i].car);

            formatted.Add($"#{i + 1} {scores[i].car} | Total: {FormatTime(scores[i].total)} | Best Lap: {FormatTime(scores[i].best)}");
        }
        PlayerPrefs.Save();

        return formatted;
    }

    public static string FormatTime(float time)
    {
        int mins = Mathf.FloorToInt(time / 60f);
        float secs = time % 60f;
        return $"{mins:00}:{secs:00.00}";
    }

    public void RestartTrack() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    public void ReturnToMainMenu() => SceneManager.LoadScene(mainMenuSceneName);
}