using UnityEngine;

/// <summary>
/// ParticleShaderFixer - Race start hote hi sabhi pink/red broken particles disable karta hai.
/// Kisi bhi GameObject par attach karo in Kota_Race scene.
/// </summary>
public class ParticleShaderFixer : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Automatically fix on Awake (recommended: true)")]
    public bool fixOnAwake = true;

    // Any particle system whose name contains these words gets disabled
    private static readonly string[] BAD_PARTICLE_NAMES =
    {
        "backfire", "burnout", "skid", "fuzz", "smoke",
        "mana shield", "stabeffect", "fire", "flame",
        "exhaust", "boost", "nitro_effect", "trail",
        "sparks", "dust", "splash", "debris"
    };

    void Awake()
    {
        if (fixOnAwake)
            FixAllParticles();
    }

    public void FixAllParticles()
    {
        int disabledCount = 0;

        var allPS = FindObjectsByType<ParticleSystem>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var ps in allPS)
        {
            if (ps == null) continue;

            string nameLower = ps.gameObject.name.ToLower();

            // ── Check 1: Bad-named particles → disable ─────────────────────
            bool isBadName = false;
            foreach (var bad in BAD_PARTICLE_NAMES)
            {
                if (nameLower.Contains(bad)) { isBadName = true; break; }
            }

            // ── Check 2: Broken/non-URP shader → disable ───────────────────
            bool isBrokenShader = false;
            var psr = ps.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                var mat = psr.sharedMaterial;
                if (mat == null || mat.shader == null)
                {
                    isBrokenShader = true;
                }
                else
                {
                    string sName = mat.shader.name;
                    if (sName == "Hidden/InternalErrorShader" ||
                        sName == "Standard" ||
                        sName.Contains("Legacy") ||
                        (!sName.StartsWith("Universal Render Pipeline") &&
                         !sName.StartsWith("TextMeshPro") &&
                         !sName.StartsWith("Skybox") &&
                         !sName.StartsWith("GUI")))
                    {
                        isBrokenShader = true;
                    }
                }
            }

            if (isBadName || isBrokenShader)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
                disabledCount++;
            }
        }

        Debug.Log($"[ParticleShaderFixer] Disabled {disabledCount} broken/bad particle systems.");
    }
}
