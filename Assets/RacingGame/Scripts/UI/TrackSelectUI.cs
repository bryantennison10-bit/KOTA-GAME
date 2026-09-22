using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// TrackSelectUI - Track Selection Screen ka runtime logic.
/// Attach this to the TrackSelectCanvas in your scene.
///
/// Flow: MainMenu → TrackSelectScreen → Kota_Race OR SpaceRace scene
/// </summary>
public class TrackSelectUI : MonoBehaviour
{
    [Header("Track Card Buttons")]
    [Tooltip("Button for Kota City Track")]
    public Button kotaButton;

    [Tooltip("Button for Space Track")]
    public Button spaceButton;

    [Tooltip("Button to confirm and start racing")]
    public Button startRaceButton;

    [Tooltip("Back button to return to main menu")]
    public Button backButton;

    [Header("Selection Highlight Panels")]
    [Tooltip("Highlight ring/border shown on selected Kota card")]
    public GameObject kotaSelectedGlow;

    [Tooltip("Highlight ring/border shown on selected Space card")]
    public GameObject spaceSelectedGlow;

    [Header("Track Info Text")]
    [Tooltip("Shows the currently selected track name")]
    public TextMeshProUGUI selectedTrackNameText;

    [Tooltip("Shows the currently selected track description")]
    public TextMeshProUGUI selectedTrackDescText;

    [Header("Scene Names (must match Build Settings)")]
    public string kotaSceneName  = "Kota_Race";
    public string spaceSceneName = "SpaceRace";
    public string mainMenuSceneName = "MainMenu";

    // ── Private State ──────────────────────────────────────────────────────
    private string _selectedTrack = "Kota_Race"; // Default: Kota

    // Track info data
    private static readonly string[] TrackNames = { "🏙️ KOTA CITY TRACK", "🚀 SPACE RACE TRACK" };
    private static readonly string[] TrackDescs =
    {
        "Kota ki asli sadkon par race karo!\nTight corners, city roads,\nreal street racing experience.",
        "Space mein seedhe track par\n3 KM ki ulti rocket speed!\nFloating asteroids, neon borders."
    };

    void Start()
    {
        // Wire up buttons
        if (kotaButton  != null) kotaButton.onClick.AddListener(SelectKota);
        if (spaceButton != null) spaceButton.onClick.AddListener(SelectSpace);
        if (startRaceButton != null) startRaceButton.onClick.AddListener(StartRace);
        if (backButton  != null) backButton.onClick.AddListener(GoBack);

        // Restore previously selected track if any
        if (GameDataManager.Instance != null &&
            !string.IsNullOrEmpty(GameDataManager.Instance.SelectedTrackScene))
        {
            _selectedTrack = GameDataManager.Instance.SelectedTrackScene;
        }

        RefreshUI();
    }

    // ── Select Kota ────────────────────────────────────────────────────────
    public void SelectKota()
    {
        _selectedTrack = kotaSceneName;
        RefreshUI();
    }

    // ── Select Space ───────────────────────────────────────────────────────
    public void SelectSpace()
    {
        _selectedTrack = spaceSceneName;
        RefreshUI();
    }

    // ── Start Race ─────────────────────────────────────────────────────────
    public void StartRace()
    {
        // Save selection
        if (GameDataManager.Instance != null)
            GameDataManager.Instance.SelectedTrackScene = _selectedTrack;

        // Load the chosen scene
        SceneManager.LoadScene(_selectedTrack);
    }

    // ── Go Back ────────────────────────────────────────────────────────────
    public void GoBack()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }

    // ── Refresh UI State ───────────────────────────────────────────────────
    void RefreshUI()
    {
        bool isKota = (_selectedTrack == kotaSceneName);

        // Glow highlights
        if (kotaSelectedGlow  != null) kotaSelectedGlow.SetActive(isKota);
        if (spaceSelectedGlow != null) spaceSelectedGlow.SetActive(!isKota);

        // Info text
        int idx = isKota ? 0 : 1;
        if (selectedTrackNameText != null) selectedTrackNameText.text = TrackNames[idx];
        if (selectedTrackDescText != null) selectedTrackDescText.text = TrackDescs[idx];
    }
}
