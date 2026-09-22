using UnityEngine;

public class WaterRespawnTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // Check if the object that entered is a car
        if (other.CompareTag("Car"))
        {
            // Try to get CarController from the object or its parents
            CarController car = other.GetComponentInParent<CarController>();

            if (car != null)
            {
                car.ResetPosition();
                Debug.Log("🚗 Car fell into water → Respawned!");
            }
        }
    }
}
