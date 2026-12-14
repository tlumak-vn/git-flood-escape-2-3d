using UnityEngine;
using TMPro;

public class scr_GAME_MANAGER : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    public static scr_GAME_MANAGER box_scr_game_manager;

    [Header("МОНЕТИ")]
    public TextMeshProUGUI txt_coins;
    private int coins_count = 0;

    [Header("ЗДОРОВ'Я / КИСЕНЬ (UI ГРАВЦЯ)")]
    public TextMeshProUGUI txt_hp;
    public TextMeshProUGUI txt_oxygen;
    public TextMeshProUGUI txt_stamina;

    [Header("ЧЕКПОІНТИ")]
    private Vector3 checkpoint_position;

    [Header("СМЕРТЬ ГРАВЦЯ")]
    public bool is_player_dead = false;

    ////////////////////////////////////////////////////////////
    ///////////////// 🔸 БЛОКУВАННЯ ВВОДУ 🔸 //////////////////
    ////////////////////////////////////////////////////////////
    // Два незалежні статичні прапорці замість одного is_input_locked:
    //
    //  is_look_locked - камера, миша, зум, ПКМ-шутер, зброя, клавіша G.
    //                   Ставлять І радіальне меню, І діалог.
    //  is_move_locked - WASD, Shift, стрибок.
    //                   Ставить ТІЛЬКИ діалог (меню рух не блокує).
    //
    // Гравітація і controller.Move() у scr_PLAYER працюють ЗАВЖДИ.
    public static bool is_look_locked = false;
    public static bool is_move_locked = false;

    // Номер кадру, в якому востаннє закрилось меню/діалог. Потрібен, щоб
    // та сама клавіша G (закрила меню/діалог) не відкрила меню знову
    // в цьому ж кадрі через іншій скрипт (порядок Update не гарантований).
    public static int last_ui_close_frame = -1;

    ///////////////////// 🔸 AWAKE 🔸 /////////////////////
    void Awake()
    {
        box_scr_game_manager = this;

        // Статичні поля можуть "пережити" перезапуск Play (якщо вимкнений Domain Reload).
        is_look_locked = false;
        is_move_locked = false;
        last_ui_close_frame = -1;
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 МОНЕТИ 🔸 /////////////////////
    public void fn_add_coins(int amount)
    {
        coins_count += amount;
        fn_update_coins_ui();
    }

    private void fn_update_coins_ui()
    {
        if (txt_coins != null)
            txt_coins.text = "Coins: " + coins_count;
    }

    ///////////////////// 🔸 ЗДОРОВ'Я / КИСЕНЬ 🔸 /////////////////////
    public void fn_update_hp(float current, float max)
    {
        if (txt_hp != null)
            txt_hp.text = "HP " + Mathf.CeilToInt(current);
    }

    public void fn_update_oxygen(float current, float max)
    {
        if (txt_oxygen != null)
            txt_oxygen.text = "OXY " + Mathf.CeilToInt(current);
    }

    public void fn_update_stamina(float current, float max)
    {
        if (txt_stamina != null)
            txt_stamina.text = "STAMINA " + Mathf.CeilToInt(current);
    }

    ///////////////////// 🔸 ЧЕКПОІНТИ 🔸 /////////////////////
    public void fn_set_checkpoint(Vector3 position)
    {
        checkpoint_position = position;
    }

    public Vector3 fn_get_checkpoint_position()
    {
        return checkpoint_position;
    }

    ///////////////////// 🔸 СМЕРТЬ ГРАВЦЯ 🔸 /////////////////////
    public void fn_player_died()
    {
        if (is_player_dead) return;

        is_player_dead = true;
        Debug.Log("[scr_GAME_MANAGER] Гравець загинув.");
    }

    public void fn_player_respawned()
    {
        is_player_dead = false;
    }
}
