using UnityEngine;
using PG_Physics.Wheel;

/// <summary>
/// Wheel — visual + physics update wrapper.
/// Ported from old project (FXController references removed for standalone use).
/// </summary>
[System.Serializable]
public struct Wheel
{
    public WheelCollider WheelCollider;
    public Transform     WheelView;          // Visual mesh transform
    public float         SlipForSkid;        // Slip threshold to show skid marks (unused in base version)

    // Slip values (read-only via properties)
    public float CurrentForwardSlip   { get; private set; }
    public float CurrentSidewaysSlip  { get; private set; }
    public float CurrentMaxSlip       => Mathf.Max(CurrentForwardSlip, CurrentSidewaysSlip);

    public WheelHit GetHit => Hit;
    WheelHit Hit;

    PG_WheelCollider m_PGWC;
    public PG_WheelCollider PG_WheelCollider
    {
        get
        {
            if (WheelCollider == null) return null;
            if (m_PGWC == null)
                m_PGWC = WheelCollider.GetComponent<PG_WheelCollider>();
            if (m_PGWC == null)
            {
                m_PGWC = WheelCollider.gameObject.AddComponent<PG_WheelCollider>();
                m_PGWC.CheckFirstEnable();
            }
            return m_PGWC;
        }
    }

    /// <summary>Physics update — call from FixedUpdate.</summary>
    public void FixedUpdate()
    {
        if (WheelCollider == null) return;
        if (WheelCollider.GetGroundHit(out Hit))
        {
            CurrentForwardSlip  = (CurrentForwardSlip  + Mathf.Abs(Hit.forwardSlip))  / 2f;
            CurrentSidewaysSlip = (CurrentSidewaysSlip + Mathf.Abs(Hit.sidewaysSlip)) / 2f;
        }
        else
        {
            CurrentForwardSlip  = 0f;
            CurrentSidewaysSlip = 0f;
        }
    }

    /// <summary>Visual update — syncs mesh to WheelCollider pose. Call from Update.</summary>
    public void UpdateVisual()
    {
        if (WheelView == null || WheelCollider == null) return;
        WheelCollider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        WheelView.SetPositionAndRotation(pos, rot);
    }
}
