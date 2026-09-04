using UnityEngine;

/// <summary>
/// Persistent Data Manager to store selected car, color, and track.
/// Persists across scene loading.
/// </summary>
public class GameDataManager : MonoBehaviour
{
    private static GameDataManager instance;
    public static GameDataManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("GameDataManager");
                instance = go.AddComponent<GameDataManager>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    [Header("Selections")]
    public string SelectedCarName = "Acura";
    public Color SelectedCarColor = Color.white;
    public string SelectedTrackScene = "Kota Track";

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }
}