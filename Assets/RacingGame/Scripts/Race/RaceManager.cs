using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Core Race Manager:
/// 1. 3... 2... 1... GO! Countdown at start
/// 2. Lap Tracker (Lap 1/3, 2/3, Final Lap)
/// 3. Race Stopwatch (Current Lap time, Total Race Time, Best Lap)
/// 4. Live Position Tracker (1st, 2nd, 3rd...) vs AI competitors
/// 5. Checkpoints & Finish Line detection
/// 6. Race Finished Victory / Results Screen with Restart & Main Menu
/// </summary>
public class RaceManager : MonoBehaviour
{
    public static RaceManager Instance { get; private set; }

    [Header("Race Configuration")]
    [SerializeField] private int totalLaps = 3;
    [SerializeField] private bool autoStartCountdown = true;

    [Header("Player & Competitors")]
    [SerializeField] private CarController playerCar;
    [SerializeField] private List<AICarController> aiRacers = new List<AICarController>();

    [Header("UI Overlay - Race HUD")]
    [SerializeField] private TextMeshProUGUI countdownText;
    [SerializeField] private TextMeshProUGUI lapCounterText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI positionText;
    [SerializeField] private GameObject raceHudPanel;

    [Header("UI Overlay - Finish Screen")]
    [SerializeField] private GameObject finishPanel;
    [SerializeField] private TextMeshProUGUI finishPositionText;
    [SerializeField] private TextMeshProUGUI totalTimeText;
    [SerializeField] private TextMeshProUGUI bestLapText;
    [SerializeField] private Button restartRaceButton;
    [SerializeField] private Button exitToMenuButton;

    // Race State
    public bool IsRaceStarted { get; private set; }
    public bool IsRaceFinished { get; private set; }
    public int CurrentLap { get; private set; } = 1;
    public int PlayerPosition { get; private set; } = 1;

    private float raceTime = 0f;
    private float currentLapTime = 0f;
    private float bestLapTime = float.MaxValue;
    private bool halfTrackPassed = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) { Destroy(gameObject); return; }
    }

    private void Start()
    {
        Time.timeScale = 1f;
        CurrentLap = 1;
        halfTrackPassed = false;
        IsRaceFinished = false;
        IsRaceStarted = false;

        // ── Cleanup: Remove SpaceRaceTrack if accidentally left in Kota scene
        var spaceTrack = GameObject.Find("SpaceRaceTrack_Root");
        if (spaceTrack != null)
        {
            Destroy(spaceTrack);
            Debug.Log("[RaceManager] Removed SpaceRaceTrack_Root from Kota scene.");
        }

        // ── Force-hide FinishResultsPanel by reference OR by name search ───
        if (finishPanel != null)
        {
            finishPanel.SetActive(false);
        }
        else
        {
            // Reference nahi mili — naam se dhundo
            var fp = GameObject.Find("FinishResultsPanel");
            if (fp != null)
            {
                fp.SetActive(false);
                finishPanel = fp; // Auto-assign for later use
            }
            // Also try finding in canvas children
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var t = canvas.transform.Find("FinishResultsPanel");
                if (t != null) { t.gameObject.SetActive(false); finishPanel = t.gameObject; }
            }
        }

        // ── Force-hide CountdownText ─────────────────────────────────────────
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
        else
        {
            var ct = GameObject.Find("CountdownText");
            if (ct != null) ct.SetActive(false);
        }

        FindRacers();
        SetupFinishButtons();

        if (autoStartCountdown)
            StartCoroutine(CountdownRoutine());
    }

    private void FindRacers()
    {
        if (playerCar == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) playerCar = p.GetComponent<CarController>();
            if (playerCar == null) playerCar = Object.FindAnyObjectByType<CarController>();
        }

        aiRacers.Clear();
        aiRacers.AddRange(Object.FindObjectsByType<AICarController>(FindObjectsSortMode.None));
    }

    private void SetupFinishButtons()
    {
        if (restartRaceButton != null)
        {
            restartRaceButton.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        if (exitToMenuButton != null)
        {
            exitToMenuButton.onClick.AddListener(() =>
            {
                Time.timeScale = 1f;
                if (Application.CanStreamedLevelBeLoaded("MainMenu")) SceneManager.LoadScene("MainMenu");
                else SceneManager.LoadScene(0);
            });
        }
    }

    private IEnumerator CountdownRoutine()
    {
        IsRaceStarted = false;
        if (playerCar != null) playerCar.enabled = false; // Freeze player controls during countdown
        foreach (var ai in aiRacers) if (ai != null) ai.SetRaceStarted(false);

        if (countdownText != null)
        {
            countdownText.text = "";
            countdownText.gameObject.SetActive(true);
        }

        yield return new WaitForSeconds(0.3f);

        // 3
        SetCountdownText("3", Color.red, 1.2f);
        yield return new WaitForSeconds(1.0f);

        // 2
        SetCountdownText("2", new Color(1f, 0.5f, 0f), 1.2f); // Orange
        yield return new WaitForSeconds(1.0f);

        // 1
        SetCountdownText("1", Color.yellow, 1.2f);
        yield return new WaitForSeconds(1.0f);

        // GO!
        SetCountdownText("GO!", Color.green, 1.4f);
        IsRaceStarted = true;
        if (playerCar != null) playerCar.enabled = true;
        FindRacers();
        foreach (var ai in aiRacers) if (ai != null) ai.SetRaceStarted(true);

        yield return new WaitForSeconds(1.0f);
        if (countdownText != null)
        {
            countdownText.text = "";
            countdownText.gameObject.SetActive(false);
        }
    }

    private void SetCountdownText(string text, Color col, float scale)
    {
        if (countdownText != null)
        {
            countdownText.text = text;
            countdownText.color = col;
            countdownText.transform.localScale = Vector3.one * scale;
        }
    }

    private void Update()
    {
        if (!IsRaceStarted || IsRaceFinished) return;

        raceTime += Time.deltaTime;
        currentLapTime += Time.deltaTime;

        UpdateHud();
        CalculatePositions();
    }

    private void UpdateHud()
    {
        // 1. Lap Counter Display
        if (lapCounterText != null)
        {
            lapCounterText.text = string.Format("LAP  {0}/{1}", Mathf.Clamp(CurrentLap, 1, totalLaps), totalLaps);
        }

        // 2. Stopwatch Timer Display: mm:ss.ff
        if (timerText != null)
        {
            int minutes = Mathf.FloorToInt(raceTime / 60f);
            int seconds = Mathf.FloorToInt(raceTime % 60f);
            int fraction = Mathf.FloorToInt((raceTime * 100f) % 100f);
            timerText.text = string.Format("{0:00}:{1:00}.{2:00}", minutes, seconds, fraction);
        }

        // 3. Position Display
        if (positionText != null)
        {
            int totalRacers = aiRacers.Count + 1;
            string suffix = PlayerPosition == 1 ? "ST" : PlayerPosition == 2 ? "ND" : PlayerPosition == 3 ? "RD" : "TH";
            positionText.text = string.Format("{0}{1} / {2}", PlayerPosition, suffix, totalRacers);
        }
    }

    private void CalculatePositions()
    {
        if (playerCar == null) return;

        int aheadCount = 0;
        var circuit = Object.FindAnyObjectByType<WaypointCircuit>();
        if (circuit != null && circuit.Waypoints != null && circuit.Waypoints.Count > 0)
        {
            float playerDist = EstimateCarProgress(playerCar.transform.position, circuit);
            float playerTotalScore = (CurrentLap - 1) * circuit.Length + playerDist;

            foreach (var ai in aiRacers)
            {
                if (ai != null)
                {
                    float aiScore = (ai.CurrentProgress / circuit.Waypoints.Count) * circuit.Length;
                    if (aiScore > playerTotalScore) aheadCount++;
                }
            }
        }
        else
        {
            Vector3 refForward = playerCar.transform.forward;
            Vector3 refPos = playerCar.transform.position;
            foreach (var ai in aiRacers)
            {
                if (ai != null)
                {
                    float forwardOffset = Vector3.Dot(ai.transform.position - refPos, refForward);
                    if (forwardOffset > 1.5f) aheadCount++;
                }
            }
        }
        PlayerPosition = aheadCount + 1;
    }

    private float EstimateCarProgress(Vector3 pos, WaypointCircuit circuit)
    {
        float nearest = float.MaxValue;
        int nearestIdx = 0;
        for (int i = 0; i < circuit.Waypoints.Count; i++)
        {
            float d = Vector3.Distance(pos, circuit.Waypoints[i].position);
            if (d < nearest) { nearest = d; nearestIdx = i; }
        }
        return (float)nearestIdx / circuit.Waypoints.Count * circuit.Length;
    }

    /// <summary>
    /// Called when player crosses halfway checkpoint to prevent finish line cheat
    /// </summary>
    public void OnHalfwayCheckpointCrossed()
    {
        halfTrackPassed = true;
    }

    /// <summary>
    /// Called when player crosses the start/finish line trigger
    /// </summary>
    public void OnFinishLineCrossed()
    {
        if (!IsRaceStarted || IsRaceFinished) return;

        // Player must have completed the lap and passed halfway checkpoint!
        // At race start, halfTrackPassed is false, so crossing the starting line will NOT finish the lap.
        if (!halfTrackPassed) return;
        halfTrackPassed = false;

        // Record Best Lap
        if (currentLapTime < bestLapTime)
        {
            bestLapTime = currentLapTime;
        }
        currentLapTime = 0f;

        if (CurrentLap >= totalLaps)
        {
            FinishRace();
        }
        else
        {
            CurrentLap++;
        }
    }

    private void FinishRace()
    {
        IsRaceFinished = true;
        Time.timeScale = 0.3f; // Dramatic slow motion on finish!

        if (finishPanel != null)
        {
            finishPanel.SetActive(true);

            if (finishPositionText != null)
            {
                string suffix = PlayerPosition == 1 ? "ST" : PlayerPosition == 2 ? "ND" : PlayerPosition == 3 ? "RD" : "TH";
                finishPositionText.text = string.Format("{0}{1} PLACE!", PlayerPosition, suffix);
                finishPositionText.color = PlayerPosition == 1 ? new Color(1f, 0.85f, 0.2f) : Color.white;
            }

            if (totalTimeText != null)
            {
                int min = (int)(raceTime / 60f);
                int sec = (int)(raceTime % 60f);
                int ms = (int)((raceTime * 100f) % 100f);
                totalTimeText.text = string.Format("TOTAL TIME: {0:00}:{1:00}.{2:00}", min, sec, ms);
            }

            if (bestLapText != null && bestLapTime < 9999f)
            {
                int min = (int)(bestLapTime / 60f);
                int sec = (int)(bestLapTime % 60f);
                int ms = (int)((bestLapTime * 100f) % 100f);
                bestLapText.text = string.Format("BEST LAP: {0:00}:{1:00}.{2:00}", min, sec, ms);
            }
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}