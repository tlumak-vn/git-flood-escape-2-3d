using UnityEngine;

public class script_water_activator : MonoBehaviour
{
    public script_moving_water water_object;
    private bool is_triggered = false;

    void OnCollisionEnter(Collision collision) // Collider is_trigger = false
    {

        if (is_triggered) return;

        if (collision.gameObject.GetComponent<playercontroller>() == null) return;

        is_triggered = true;

        if (water_object != null)
        {
            water_object.Activate();
        }

        else
            Debug.LogWarning("[WaterActivator] Не назначен объект WaterRising!");
    }
}
