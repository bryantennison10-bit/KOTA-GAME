using UnityEngine;

namespace PG_Physics.Wheel
{
    /// <summary>
    /// WheelCollider wrapper — friction, spring, damper settings.
    /// Ported from old project (Photon removed).
    /// </summary>
    [RequireComponent(typeof(WheelCollider))]
    public class PG_WheelCollider : MonoBehaviour
    {
        [SerializeField] PG_WheelColliderConfig WheelConfig;

        [SerializeField, HideInInspector] WheelCollider m_WheelCollider;
        [SerializeField, HideInInspector] Rigidbody m_RB;

        public WheelCollider WheelCollider
        {
            get
            {
                if (m_WheelCollider == null)
                    m_WheelCollider = GetComponent<WheelCollider>();
                return m_WheelCollider;
            }
        }

        public Rigidbody RB
        {
            get
            {
                if (m_RB == null)
                    m_RB = WheelCollider.attachedRigidbody;
                return m_RB;
            }
        }

        public void UpdateStiffness(float forward, float sideways)
        {
            var forwardFriction  = WheelCollider.forwardFriction;
            var sidewaysFriction = WheelCollider.sidewaysFriction;

            forwardFriction.stiffness  = forward;
            sidewaysFriction.stiffness = sideways;

            WheelCollider.forwardFriction  = forwardFriction;
            WheelCollider.sidewaysFriction = sidewaysFriction;
        }

        public void UpdateConfig()          => UpdateConfig(WheelConfig);

        public void UpdateConfig(PG_WheelColliderConfig newConfig)
        {
            if (RB == null)
            {
                Debug.LogError("WheelCollider without attached RigidBody");
                return;
            }

            WheelConfig.ForwardFriction  = newConfig.ForwardFriction;
            WheelConfig.SidewaysFriction = newConfig.SidewaysFriction;

            if (newConfig.IsFullConfig)
            {
                float springValue = Mathf.Lerp(MinSpring, MaxSpring, newConfig.Spring);
                float damperValue = Mathf.Lerp(MinDamper, MaxDamper, newConfig.Damper);

                JointSpring spring = new JointSpring
                {
                    spring         = springValue,
                    damper         = damperValue,
                    targetPosition = newConfig.TargetPoint
                };

                WheelCollider.mass                = newConfig.Mass;
                WheelCollider.radius              = newConfig.Radius;
                WheelCollider.wheelDampingRate    = newConfig.WheelDampingRate;
                WheelCollider.suspensionDistance  = newConfig.SuspensionDistance;
                WheelCollider.forceAppPointDistance = newConfig.ForceAppPointDistance;
                WheelCollider.center              = newConfig.Center;
                WheelCollider.suspensionSpring    = spring;
            }

            WheelFrictionCurve fwd = new WheelFrictionCurve
            {
                extremumSlip   = Mathf.Lerp(MinExtremumSlip,  MaxExtremumSlip,  newConfig.ForwardFriction),
                extremumValue  = Mathf.Lerp(MinExtremumValue, MaxExtremumValue, newConfig.ForwardFriction),
                asymptoteSlip  = Mathf.Lerp(MinAsymptoteSlip, MaxAsymptoteSlip, newConfig.ForwardFriction),
                asymptoteValue = Mathf.Lerp(MinAsymptoteValue,MaxAsymptoteValue,newConfig.ForwardFriction),
                stiffness      = 1
            };

            WheelFrictionCurve side = new WheelFrictionCurve
            {
                extremumSlip   = Mathf.Lerp(MinExtremumSlip,  MaxExtremumSlip,  newConfig.SidewaysFriction),
                extremumValue  = Mathf.Lerp(MinExtremumValue, MaxExtremumValue, newConfig.SidewaysFriction),
                asymptoteSlip  = Mathf.Lerp(MinAsymptoteSlip, MaxAsymptoteSlip, newConfig.SidewaysFriction),
                asymptoteValue = Mathf.Lerp(MinAsymptoteValue,MaxAsymptoteValue,newConfig.SidewaysFriction),
                stiffness      = 1
            };

            WheelCollider.forwardFriction  = fwd;
            WheelCollider.sidewaysFriction = side;
        }

        /// <summary>
        /// Call this once when the component is first added to read collider values.
        /// </summary>
        public bool CheckFirstEnable()
        {
            if (m_WheelCollider != null) return false;

            float springVal  = (WheelCollider.suspensionSpring.spring - MinSpring)  / (MaxSpring - MinSpring);
            float damperVal  = (WheelCollider.suspensionSpring.damper - MinDamper)  / (MaxDamper - MinDamper);
            float fwdFric    = (WheelCollider.forwardFriction.extremumValue  - MinExtremumValue) / (MaxExtremumValue - MinExtremumValue);
            float sideFric   = (WheelCollider.sidewaysFriction.extremumValue - MinExtremumValue) / (MaxExtremumValue - MinExtremumValue);

            WheelConfig = new PG_WheelColliderConfig
            {
                Mass                 = WheelCollider.mass,
                Radius               = WheelCollider.radius,
                WheelDampingRate     = WheelCollider.wheelDampingRate,
                SuspensionDistance   = WheelCollider.suspensionDistance,
                ForceAppPointDistance= WheelCollider.forceAppPointDistance,
                Center               = WheelCollider.center,
                TargetPoint          = WheelCollider.suspensionSpring.targetPosition,
                Spring               = springVal,
                Damper               = damperVal,
                ForwardFriction      = fwdFric,
                SidewaysFriction     = sideFric
            };
            return true;
        }

        // Spring constants
        const float MinSpring = 0f,      MaxSpring = 60000f;
        const float MinDamper = 0f,      MaxDamper = 10000f;

        // Friction constants
        const float MinExtremumSlip   = 0.4f,  MaxExtremumSlip   = 0.4f;
        const float MinExtremumValue  = 0.7f,  MaxExtremumValue  = 4.5f;
        const float MinAsymptoteSlip  = 0.6f,  MaxAsymptoteSlip  = 0.6f;
        const float MinAsymptoteValue = 0.65f, MaxAsymptoteValue = 4f;
    }

    [System.Serializable]
    public struct PG_WheelColliderConfig
    {
        public bool IsFullConfig;

        public float Mass;
        public float Radius;
        public float WheelDampingRate;
        public float SuspensionDistance;
        public float ForceAppPointDistance;
        public Vector3 Center;

        // Suspension spring
        public float Spring;
        public float Damper;
        public float TargetPoint;

        // Friction (0-1 range)
        public float ForwardFriction;
        public float SidewaysFriction;
    }
}
