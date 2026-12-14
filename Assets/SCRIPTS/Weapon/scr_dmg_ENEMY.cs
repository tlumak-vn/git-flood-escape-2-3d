using UnityEngine;

// Єдиний скрипт для всього, що можна пошкодити/знищити зброєю.
// Замінює собою окремі IDamageable + scr_HEALTH_dummy - тепер зброя
// шукає компонент саме цього типу напряму, без інтерфейсу.
public class scr_dmg_ENEMY : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ЗДОРОВ'Я")]
    public float health = 100f;
    public float max_health = 100f;
    public bool is_dead = false;

    [Header("СМЕРТЬ")]
    public AudioClip death_sound;
    public float destroy_delay = 0f;

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    public void fn_take_damage(float amount)
    {
        if (is_dead) return;

        health -= amount;
        Debug.Log("[" + gameObject.name + "] Отримано урон: " + amount + " | Залишилось HP: " + Mathf.Max(health, 0f));

        if (health <= 0f)
        {
            fn_die();
        }
    }

    private void fn_die()
    {
        is_dead = true;
        Debug.Log("[" + gameObject.name + "] Знищено.");

        if (death_sound != null)
        {
            AudioSource.PlayClipAtPoint(death_sound, transform.position);
        }

        Destroy(gameObject, destroy_delay);
    }
}
