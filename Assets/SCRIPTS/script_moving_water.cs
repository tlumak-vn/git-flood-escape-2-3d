using Unity.VisualScripting;
using UnityEngine;

public class script_moving_water : MonoBehaviour
{
    ///////////////////// 🔸 ПОДЪЁМ ВОДЫ 🔸 /////////////////////
    [Header("ПІДЙОМ ВОДИ")]
    public float rise_speed = 0.05f;
    public float max_height = 30f;
    public bool is_active = false;
    private float bottom_world_y;
    private Transform tr;

    ///////////////////// 🔸 ВЛИЯНИЕ НА ИГРОКА 🔸 /////////////////////
    [Header("КИСЕНЬ / ЗДОРОВ'Я")]
    public float oxy_drain_speed = 30f;
    public float oxy_hp_drain_speed = 15f;
    public float oxy_regen_speed = 8f;
    public float timer_oxy_regen_outside_water = 2f;

    private playercontroller script_player;
    private bool player_in_water = false;
    private float timer_outside_water = 0f;

    void Awake()
    {
        tr = transform;
        bottom_world_y = transform.position.y - tr.localScale.y / 2;
        GetComponent<Collider>().isTrigger = true; // ВОДА: is_trigger = true
    }

    void Update()
    {
        fn_rise_water();
        fn_water_effect_player();
    }

    ///////////////////// 🔸 ЗРОСТАННЯ ВОДИ 🔸 /////////////////////
    private void fn_rise_water()
    {
        if (!is_active) return;

        float current_height = tr.localScale.y;
        if (current_height >= max_height) return;

        float delta = rise_speed * Time.deltaTime;
        float new_height = Mathf.Min(current_height + delta, max_height);

        Vector3 scale = tr.localScale;
        scale.y = new_height;
        tr.localScale = scale;

        Vector3 pos = tr.position;
        pos.y = bottom_world_y + new_height / 2;
        tr.position = pos;
    }

    ///////////////////// 🔸 ВПЛИВ ВОДИ НА ГРАВЦЯ 🔸 /////////////////////
    private void fn_water_effect_player()
    {
        if (script_player == null) return;
        if (script_player.is_dead) return;

        if (player_in_water)
        {
            timer_outside_water = 0f;

            script_player.oxygen -= oxy_drain_speed * Time.deltaTime;
            script_player.oxygen = Mathf.Max(0f, script_player.oxygen);

            if (script_player.oxygen <= 0f)
            {
                script_player.health -= oxy_hp_drain_speed * Time.deltaTime;
                script_player.health = Mathf.Max(0f, script_player.health);
                // смерть обработает сам scr_PLAYER, когда health <= 0
            }
        }
        else
        {
            timer_outside_water += Time.deltaTime;

            if (timer_outside_water >= timer_oxy_regen_outside_water)
            {
                script_player.oxygen += oxy_regen_speed * Time.deltaTime;
                script_player.oxygen = Mathf.Min(script_player.max_oxygen, script_player.oxygen);
            }
        }
    }

    ///////////////////// 🔸 TRIGGER 🔸 /////////////////////
    void OnTriggerEnter(Collider other)
    {
        fn_set_player_touching(other, true);
    }

    void OnTriggerStay(Collider other)
    {
        fn_set_player_touching(other, true);
    }

    void OnTriggerExit(Collider other)
    {
        fn_set_player_touching(other, false);
    }

    private void fn_set_player_touching(Collider other, bool value)
    {
        playercontroller p = other.GetComponent<playercontroller>();
        if (p == null) return;

        script_player = p; // кэшируем ссылку на игрока
        player_in_water = value;

        if (value)
            timer_outside_water = 0f;
    }

    ///////////////////// 🔸 АКТИВАЦИЯ 🔸 /////////////////////
    public void Activate()
    {
        is_active = true;
        Debug.Log("[WaterRising] Вода активирована!");
    }
}