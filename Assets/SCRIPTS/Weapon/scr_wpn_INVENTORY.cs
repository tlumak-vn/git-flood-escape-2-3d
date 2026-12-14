using UnityEngine;
using UnityEngine.InputSystem;

public class scr_wpn_INVENTORY : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ІНВЕНТАР ЗБРОЇ")]
    public scr_wpn_BASE[] weapons;
    public scr_CAMERA camera_script;

    private int current_weapon_index = 0;

    private static readonly Key[] slot_keys = new Key[]
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        if (camera_script == null)
        {
            Debug.LogError("[scr_wpn_INVENTORY] Не призначено camera_script! Стрільба працювати не буде.");
        }

        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] == null) continue;

            weapons[i].fn_set_aim_source(camera_script.transform);
            weapons[i].gameObject.SetActive(i == current_weapon_index);
        }
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        // Радіальне меню / діалог: ні стрільби, ні перезарядки, ні зміни зброї.
        // (Цифри 1-9 в діалозі обирають варіанти відповіді - вони не повинні
        // одночасно перемикати зброю.)
        if (scr_GAME_MANAGER.is_look_locked) return;

        fn_handle_weapon_switch_input();

        // ЄДИНА точка входу для вогню/перезарядки - обидві функції нижче
        // викликаються ЛИШЕ якщо camera_script реально в режимі шутера.
        if (camera_script != null && camera_script.is_shooter_mode)
        {
            fn_handle_fire_input();
            fn_handle_reload_input();
        }
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    private void fn_handle_weapon_switch_input()
    {
        int max_index = Mathf.Min(weapons.Length, slot_keys.Length);
        for (int i = 0; i < max_index; i++)
        {
            if (Keyboard.current[slot_keys[i]].wasPressedThisFrame)
            {
                fn_switch_weapon(i);
            }
        }
    }

    public void fn_switch_weapon(int index)
    {
        if (index < 0 || index >= weapons.Length) return;
        if (index == current_weapon_index) return;
        if (weapons[index] == null) return;

        if (weapons[current_weapon_index] != null)
            weapons[current_weapon_index].gameObject.SetActive(false);

        current_weapon_index = index;
        weapons[current_weapon_index].gameObject.SetActive(true);
    }

    private void fn_handle_fire_input()
    {
        scr_wpn_BASE active_weapon = weapons[current_weapon_index];
        if (active_weapon == null) return;

        bool is_trigger_pressed_this_frame = Mouse.current.leftButton.wasPressedThisFrame;
        bool is_trigger_held = Mouse.current.leftButton.isPressed;

        active_weapon.fn_try_fire(is_trigger_pressed_this_frame, is_trigger_held);
    }

    private void fn_handle_reload_input()
    {
        if (!Keyboard.current.rKey.wasPressedThisFrame) return;

        scr_wpn_BASE active_weapon = weapons[current_weapon_index];
        if (active_weapon != null) active_weapon.fn_start_reload();
    }

    public void fn_equip_weapon(int slot_index, scr_wpn_BASE weapon)
    {
        if (slot_index < 0 || slot_index >= weapons.Length) return;
        if (weapon == null) return;

        weapons[slot_index] = weapon;
        weapon.fn_set_aim_source(camera_script.transform);
        weapon.gameObject.SetActive(slot_index == current_weapon_index);
    }
}
