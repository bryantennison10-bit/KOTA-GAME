using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Master Main Menu Controller:
/// 1. Home Panel (Single Player Play, Garage, Settings, Quit)
/// 2. Car Showroom Panel (Next/Prev car, 3D turntable rotation, color customization)
/// 3. Track Select Panel (Kota Track, Delhi, Mumbai, Jaipur with live preview & Start Race)
/// </summary>
public class MainShowroomMenuUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject carSelectPanel;
    [SerializeField] private GameObject trackSelectPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Home Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button garageButton;
    [SerializeField] private Button homeSettingsButton;
    [SerializeField] private Button quitButton;

    [Header("Car Select UI")]
    [SerializeField] private Button nextCarBtn;
    [SerializeField] private Button prevCarBtn;
    [SerializeField] private Button carToTrackBtn;
    [SerializeField] private Button carBackToHomeBtn;
    [SerializeField] private TextMeshProUGUI carNameText;
    [SerializeField] private TextMeshProUGUI topSpeedText;
    [SerializeField] private TextMeshProUGUI horsepowerText;
    [SerializeField] private Transform carShowroomSpot;
    [SerializeField] private Button[] colorButtons;

    [Header("Car Catalog")]
    private readonly string[] carNames = {
        "Acura", "Bugatti", "Koenigsegg", "Mclaren", "Porsche",
        "BMW I8", "Camero", "Nissan 370Z", "Aspark", "Jaguar",
        "Infinity", "Falcon", "Thar", "Fortuner", "Range Rover", "baleno"
    };

    private readonly string[] carDisplayNames = {
        "ACURA NSX", "BUGATTI CHIRON", "KOENIGSEGG AGERA", "MCLAREN P1", "PORSCHE 911 GT3",
        "BMW I8 HYBRID", "CHEVROLET CAMARO", "NISSAN 370Z NISMO", "ASPARK OWL EV", "JAGUAR F-TYPE",
        "INFINITI Q60", "FALCON V8 SUPERCAR", "MAHINDRA THAR 4X4", "TOYOTA FORTUNER", "RANGE ROVER SPORT", "MARUTI BALENO RS"
    };

    private readonly string[] carTopSpeeds = {
        "307 KM/H", "420 KM/H", "445 KM/H", "350 KM/H", "318 KM/H",
        "250 KM/H", "290 KM/H", "260 KM/H", "400 KM/H", "300 KM/H",
        "250 KM/H", "295 KM/H", "175 KM/H", "190 KM/H", "230 KM/H", "180 KM/H"
    };

    private readonly string[] carHPs = {
        "573 HP", "1500 HP", "1360 HP", "903 HP", "502 HP",
        "369 HP", "455 HP", "350 HP", "1984 HP", "575 HP",
        "400 HP", "650 HP", "150 HP", "201 HP", "518 HP", "102 HP"
    };

    private int currentCarIdx = 0;

    [Header("Track Select UI")]
    [SerializeField] private Button nextTrackBtn;
    [SerializeField] private Button prevTrackBtn;
    [SerializeField] private Button startRaceBtn;
    [SerializeField] private Button trackBackBtn;
    [SerializeField] private TextMeshProUGUI trackNameText;
    [SerializeField] private TextMeshProUGUI trackLapsText;
    [SerializeField] private Image trackPreviewImage;

    [Header("Track Data")]
    [SerializeField] private Sprite[] trackSprites;
    // NOT serialized — always use these exact values (Inspector mein purani values override nahi hongi)
    private readonly string[] trackNames  = { "Kota City", "Space Race" };
    private readonly string[] trackScenes = { "Kota_Race", "SpaceRace"  };
    private int currentTrackIdx = 0;

    [Header("Audio")]
    [SerializeField] private AudioClip clickClip;
    private AudioSource audioSource;

    private GameObject currentCarInstance;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        SetupHomeButtons();
        SetupCarButtons();
        SetupTrackButtons();
    }

    private void Start()
    {
        ShowHomePanel();
        UpdateTrackDisplay();
        SpawnShowroomCarByIndex(0);
    }

    private void Update()
    {
        // Smooth turntable rotation for the car in showroom
        if (carShowroomSpot != null && currentCarInstance != null)
        {
            currentCarInstance.transform.Rotate(Vector3.up * 18f * Time.deltaTime, Space.World);
        }
    }

    private void SetupHomeButtons()
    {
        if (playButton != null) playButton.onClick.AddListener(() => { PlaySound(); ShowTrackSelectPanel(); });
        if (garageButton != null) garageButton.onClick.AddListener(() => { PlaySound(); ShowCarSelectPanel(); });
        if (homeSettingsButton != null) homeSettingsButton.onClick.AddListener(() => { PlaySound(); ShowSettingsPanel(); });
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
    }

    private void SetupCarButtons()
    {
        if (carToTrackBtn != null) carToTrackBtn.onClick.AddListener(() => { PlaySound(); ShowTrackSelectPanel(); });
        if (carBackToHomeBtn != null) carBackToHomeBtn.onClick.AddListener(() => { PlaySound(); ShowHomePanel(); });
        if (nextCarBtn != null) nextCarBtn.onClick.AddListener(NextCar);
        if (prevCarBtn != null) prevCarBtn.onClick.AddListener(PrevCar);

        // Setup color picker buttons if wired
        if (colorButtons != null && colorButtons.Length > 0)
        {
            Color[] colors = { Color.white, Color.red, new Color(0.1f, 0.45f, 0.9f), Color.black, new Color(0.95f, 0.8f, 0.1f) };
            for (int i = 0; i < colorButtons.Length && i < colors.Length; i++)
            {
                int idx = i;
                colorButtons[i].onClick.AddListener(() => SetCarColor(colors[idx]));
            }
        }
    }

    private void SetupTrackButtons()
    {
        if (nextTrackBtn != null) nextTrackBtn.onClick.AddListener(NextTrack);
        if (prevTrackBtn != null) prevTrackBtn.onClick.AddListener(PrevTrack);
        if (trackBackBtn != null) trackBackBtn.onClick.AddListener(() => { PlaySound(); ShowHomePanel(); });
        if (startRaceBtn != null) startRaceBtn.onClick.AddListener(LaunchRace);
    }

    public void ShowHomePanel()
    {
        if (homePanel != null) homePanel.SetActive(true);
        if (carSelectPanel != null) carSelectPanel.SetActive(false);
        if (trackSelectPanel != null) trackSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ShowCarSelectPanel()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (carSelectPanel != null) carSelectPanel.SetActive(true);
        if (trackSelectPanel != null) trackSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ShowTrackSelectPanel()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (carSelectPanel != null) carSelectPanel.SetActive(false);
        if (trackSelectPanel != null) trackSelectPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ShowSettingsPanel()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (carSelectPanel != null) carSelectPanel.SetActive(false);
        if (trackSelectPanel != null) trackSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    private void NextCar()
    {
        PlaySound();
        currentCarIdx = (currentCarIdx + 1) % carNames.Length;
        SpawnShowroomCarByIndex(currentCarIdx);
    }

    private void PrevCar()
    {
        PlaySound();
        currentCarIdx = (currentCarIdx - 1 + carNames.Length) % carNames.Length;
        SpawnShowroomCarByIndex(currentCarIdx);
    }

    private void SpawnShowroomCarByIndex(int idx)
    {
        string carName = carNames[idx];
        GameDataManager.Instance.SelectedCarName = carName;

        if (carNameText != null) carNameText.text = carDisplayNames[idx];
        if (topSpeedText != null) topSpeedText.text = "TOP SPEED: " + carTopSpeeds[idx] + "  •  POWER: " + carHPs[idx];

        if (currentCarInstance != null) Destroy(currentCarInstance);

        string prefabPath = "Assets/ACC_Multiplayer/Prefabs/Cars/Resources/" + carName + ".prefab";
        var prefab = Resources.Load<GameObject>(carName);
#if UNITY_EDITOR
        if (prefab == null)
        {
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cars/Prefabs/" + carName + ".prefab");
            if (prefab == null) prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cars/" + carName + "/" + carName + ".prefab");
        }
#endif
        if (prefab != null && carShowroomSpot != null)
        {
            currentCarInstance = Instantiate(prefab, carShowroomSpot.position, carShowroomSpot.rotation, carShowroomSpot);
            currentCarInstance.name = "ShowroomCar_" + carName;

            // Disable physics & scripts for showroom turntable display
            var rb = currentCarInstance.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            foreach (var col in currentCarInstance.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (var uc in currentCarInstance.GetComponentsInChildren<UserControl>()) uc.enabled = false;
            foreach (var cc in currentCarInstance.GetComponentsInChildren<CarController>()) cc.enabled = false;
        }
    }

    private void SetCarColor(Color c)
    {
        PlaySound();
        GameDataManager.Instance.SelectedCarColor = c;
        if (currentCarInstance != null)
        {
            foreach (var r in currentCarInstance.GetComponentsInChildren<Renderer>())
            {
                foreach (var m in r.materials)
                {
                    if (m.name.ToLower().Contains("body") || m.name.ToLower().Contains("car"))
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                        else if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                    }
                }
            }
        }
    }

    private void NextTrack()
    {
        PlaySound();
        currentTrackIdx = (currentTrackIdx + 1) % trackNames.Length;
        UpdateTrackDisplay();
    }

    private void PrevTrack()
    {
        PlaySound();
        currentTrackIdx = (currentTrackIdx - 1 + trackNames.Length) % trackNames.Length;
        UpdateTrackDisplay();
    }

    private void UpdateTrackDisplay()
    {
        if (trackNameText != null) trackNameText.text = trackNames[currentTrackIdx];

        // Info text per track
        string info = currentTrackIdx == 1
            ? "STRAIGHT RACE  •  3 KM  •  SPACE"
            : "2 LAPS  •  KOTA CITY ROADS";
        if (trackLapsText != null) trackLapsText.text = info;

        if (trackPreviewImage != null && trackSprites != null && currentTrackIdx < trackSprites.Length)
        {
            if (trackSprites[currentTrackIdx] != null)
                trackPreviewImage.sprite = trackSprites[currentTrackIdx];
        }
        GameDataManager.Instance.SelectedTrackScene = trackScenes[currentTrackIdx];
    }

    private void LaunchRace()
    {
        PlaySound();
        string sceneToLoad = trackScenes[currentTrackIdx];

        // Save selection for other systems
        GameDataManager.Instance.SelectedTrackScene = sceneToLoad;

        // Try loading the selected scene; fallback to Kota_Race
        if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
        {
            SceneManager.LoadScene(sceneToLoad);
        }
        else
        {
            Debug.LogWarning($"[TrackSelect] Scene '{sceneToLoad}' not found in Build Settings! Falling back to Kota_Race.");
            SceneManager.LoadScene("Kota_Race");
        }
    }

    private void PlaySound()
    {
        if (audioSource != null && clickClip != null)
        {
            audioSource.PlayOneShot(clickClip);
        }
    }

    private void QuitGame()
    {
        PlaySound();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}