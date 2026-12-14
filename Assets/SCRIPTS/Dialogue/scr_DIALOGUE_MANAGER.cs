using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Логіка "естафети" у стилі Undertale: репліка NPC -> варіанти гравця -> репліка гравця -> далі.
// Клавіші: 1 - пропустити друк, 2 - продовжити, 0 - вихід (якщо діалог дозволяє), 1-9 - варіанти відповіді.
// Якщо у кроку немає player_options - після репліки NPC (клавіша 2) одразу йде наступна репліка NPC.
public class scr_DIALOGUE_MANAGER : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    public static scr_DIALOGUE_MANAGER box_scr_dialogue_manager;

    [Header("ШВИДКІСТЬ ДРУКУ")]
    public float typing_chars_per_second = 25f;

    [Header("UI - ПАНЕЛЬ ДІАЛОГУ")]
    public GameObject panel_dialogue_box; // на цьому об'єкті має бути Image (для кольору панелі)
    public TMP_Text txt_dialogue_content;
    public TMP_Text txt_dialogue_hint;
    public float panel_width = 700f;
    public float panel_min_height = 110f; // під 3 рядки мінімум
    public float text_horizontal_padding = 40f; // має збігатись із Left+Right відступами txt_dialogue_content
    public float panel_vertical_padding = 40f;  // має збігатись із Top+Bottom відступами txt_dialogue_content
    private RectTransform panel_rect;
    private Image panel_image;

    [Header("UI - ТЕКСТ ПІДКАЗКИ")]
    [Tooltip("Текст підказки, коли діалог можна перервати (is_dialogue_skipable = true). Перезаписує текст об'єкта txt_dialogue_hint на старті діалогу.")]
    public string hint_text_skipable = "1 — пропустити   2 — продовжити   0 — вихід";
    [Tooltip("Текст підказки для діалогу, який перервати не можна.")]
    public string hint_text_not_skipable = "1 — пропустити   2 — продовжити";

    [Header("UI - ПОРТРЕТИ")]
    public Image img_portrait_npc;
    public Image img_portrait_player;
    public Sprite player_portrait_sprite; // спільний спрайт гравця на всі діалоги

    // ⚙️ СТАН ЕСТАФЕТИ ⚙️
    private enum Speaker { None, Npc, Player }

    private scr_DIALOGUE_NPC_BASE current_npc;
    private int current_step_index = 0;
    private Speaker current_speaker = Speaker.None;

    private string target_full_text = "";
    private string displayed_text = "";
    private int typed_char_count = 0;
    private float typing_timer = 0f;

    private bool is_typing = false;
    private bool is_waiting_for_continue = false; // текст дописаний, чекаємо клавішу 2
    private bool is_showing_options = false;      // хід гравця - список варіантів

    private bool is_dialogue_active = false;
    public bool Is_dialogue_active => is_dialogue_active;

    // Поточний текст для показу - читається UI-скриптом.
    public string Displayed_text => displayed_text;
    public Speaker_Public Current_speaker_public => current_speaker == Speaker.Npc ? Speaker_Public.Npc : (current_speaker == Speaker.Player ? Speaker_Public.Player : Speaker_Public.None);
    public enum Speaker_Public { None, Npc, Player }

    ///////////////////// 🔸 AWAKE 🔸 /////////////////////
    void Awake()
    {
        box_scr_dialogue_manager = this;

        if (panel_dialogue_box != null)
        {
            panel_rect = panel_dialogue_box.GetComponent<RectTransform>();
            panel_image = panel_dialogue_box.GetComponent<Image>();
            panel_dialogue_box.SetActive(false);
        }

        // Портрети ховаємо на старті гри - вони з'являються лише під час діалогу.
        if (img_portrait_npc != null) img_portrait_npc.gameObject.SetActive(false);
        if (img_portrait_player != null) img_portrait_player.gameObject.SetActive(false);
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        if (!is_dialogue_active) return;

        if (is_typing)
        {
            fn_update_typing();
        }

        fn_handle_dialogue_input();
        if (!is_dialogue_active) return; // вихід міг завершити діалог

        fn_push_text_to_ui();
        fn_update_panel_size();
        fn_update_portraits();
        fn_update_hint_visibility();
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 СТАРТ / ФІНІШ 🔸 /////////////////////
    public void fn_start_dialogue(scr_DIALOGUE_NPC_BASE npc)
    {
        if (is_dialogue_active) return;
        if (npc == null || npc.steps == null || npc.steps.Length == 0) return;

        current_npc = npc;
        current_step_index = 0;
        is_dialogue_active = true;

        // Діалог забирає ВСЕ: і камеру/зброю, і рух. Гравітація при цьому
        // працює далі (scr_PLAYER.fn_movement викликається завжди).
        scr_GAME_MANAGER.is_look_locked = true;
        scr_GAME_MANAGER.is_move_locked = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (panel_dialogue_box != null) panel_dialogue_box.SetActive(true);

        // Текст підказки залежить від того, чи можна діалог перервати.
        if (txt_dialogue_hint != null)
        {
            txt_dialogue_hint.text = npc.is_dialogue_skipable ? hint_text_skipable : hint_text_not_skipable;
        }

        // Спрайт підставляємо ЛИШЕ якщо він заданий - інакше лишається той,
        // що вже стоїть на самому Image в редакторі (а не білий квадрат).
        if (img_portrait_npc != null && npc.npc_portrait != null) img_portrait_npc.sprite = npc.npc_portrait;
        if (img_portrait_player != null && player_portrait_sprite != null) img_portrait_player.sprite = player_portrait_sprite;

        fn_begin_npc_line();
    }

    public void fn_end_dialogue()
    {
        is_dialogue_active = false;
        is_typing = false;
        is_waiting_for_continue = false;
        is_showing_options = false;
        current_speaker = Speaker.None;
        current_npc = null;
        displayed_text = "";

        scr_GAME_MANAGER.is_look_locked = false;
        scr_GAME_MANAGER.is_move_locked = false;
        scr_GAME_MANAGER.last_ui_close_frame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (panel_dialogue_box != null) panel_dialogue_box.SetActive(false);
        if (img_portrait_npc != null) img_portrait_npc.gameObject.SetActive(false);
        if (img_portrait_player != null) img_portrait_player.gameObject.SetActive(false);
    }

    // Єдина точка "вийти з діалогу за бажанням гравця" (0 / Esc / G).
    // Якщо діалог не дозволяє переривання (is_dialogue_skipable = false) - нічого не робить.
    private void fn_try_exit_dialogue()
    {
        if (current_npc == null || !current_npc.is_dialogue_skipable) return;

        fn_end_dialogue();
    }

    ///////////////////// 🔸 КОЛІР ПАНЕЛІ 🔸 /////////////////////
    private void fn_apply_panel_color(Color color)
    {
        if (panel_image != null) panel_image.color = color;
    }

    // Автонаслідування без прапорця: Color в Unity не може бути "порожнім",
    // тому альфа = 0 означає "акцент не заданий" -> беремо базовий колір.
    private Color fn_resolve_accent(Color accent, Color base_color)
    {
        return accent.a > 0.001f ? accent : base_color;
    }

    ///////////////////// 🔸 РЕПЛІКА NPC 🔸 /////////////////////
    private bool fn_current_step_has_options()
    {
        var options = current_npc.steps[current_step_index].player_options;
        return options != null && options.Length > 0;
    }

    private void fn_begin_npc_line()
    {
        current_speaker = Speaker.Npc;
        var step = current_npc.steps[current_step_index];

        // Емоція кроку, або стандартний портрет NPC, якщо емоцію не задано.
        Sprite s = step.portrait_emotion != null ? step.portrait_emotion : current_npc.npc_portrait;
        if (img_portrait_npc != null && s != null) img_portrait_npc.sprite = s;

        // Колір панелі: accent_npc репліки, а якщо він не заданий (альфа 0) - bg_color_npc.
        fn_apply_panel_color(fn_resolve_accent(step.accent_npc, current_npc.bg_color_npc));

        fn_start_typing(step.npc_line);
    }

    ///////////////////// 🔸 ДРУК ПОСИМВОЛЬНО 🔸 /////////////////////
    private void fn_start_typing(string text)
    {
        target_full_text = text != null ? text : "";
        displayed_text = "";
        typed_char_count = 0;
        typing_timer = 0f;
        is_typing = true;
        is_waiting_for_continue = false;
    }

    private void fn_update_typing()
    {
        float interval = 1f / Mathf.Max(typing_chars_per_second, 0.01f);
        typing_timer += Time.deltaTime;

        while (typing_timer >= interval && typed_char_count < target_full_text.Length)
        {
            typing_timer -= interval;
            typed_char_count++;
            displayed_text = target_full_text.Substring(0, typed_char_count);
        }

        if (typed_char_count >= target_full_text.Length)
        {
            fn_finish_typing();
        }
    }

    private void fn_finish_typing()
    {
        displayed_text = target_full_text;
        is_typing = false;
        is_waiting_for_continue = true; // чекаємо клавішу 2
    }

    ///////////////////// 🔸 ВВІД: 1 (пропустити друк) / 2 (далі) / 0 (вихід) / цифри (варіанти) 🔸 /////////////////////
    private void fn_handle_dialogue_input()
    {
        if (is_showing_options)
        {
            fn_handle_options_input();
            return;
        }

        // 0 / Esc / G - вихід (лише якщо діалог дозволяє переривання).
        if (Keyboard.current.digit0Key.wasPressedThisFrame
            || Keyboard.current.escapeKey.wasPressedThisFrame
            || Keyboard.current.gKey.wasPressedThisFrame)
        {
            fn_try_exit_dialogue();
            return;
        }

        // 1 - пропустити друк (одразу показати весь текст). Лише поки йде друк.
        if (Keyboard.current.digit1Key.wasPressedThisFrame && is_typing)
        {
            fn_finish_typing();
            return;
        }

        // 2 - продовжити. Лише коли текст вже повністю надрукований.
        if (Keyboard.current.digit2Key.wasPressedThisFrame && is_waiting_for_continue)
        {
            fn_advance_after_line();
        }
    }

    private void fn_advance_after_line()
    {
        if (current_speaker == Speaker.Npc)
        {
            // Є варіанти - хід гравця. Немає - одразу наступна репліка NPC.
            if (fn_current_step_has_options()) fn_show_player_options();
            else fn_advance_to_next_step();
        }
        else // Speaker.Player
        {
            fn_advance_to_next_step();
        }
    }

    ///////////////////// 🔸 ХІД ГРАВЦЯ: ВАРІАНТИ ВІДПОВІДІ 🔸 /////////////////////
    private void fn_show_player_options()
    {
        current_speaker = Speaker.Player;
        is_waiting_for_continue = false;
        is_showing_options = true;

        // На час вибору: стандартний портрет і базовий колір гравця
        // (акцент конкретної відповіді застосується після вибору).
        if (img_portrait_player != null && player_portrait_sprite != null)
            img_portrait_player.sprite = player_portrait_sprite;
        fn_apply_panel_color(current_npc.bg_color_player);

        var options = current_npc.steps[current_step_index].player_options;
        bool is_exit_line_shown = current_npc.is_dialogue_skipable;

        // Варіанти показуються ОДРАЗУ (не посимвольно).
        string options_text = "";
        if (options != null)
        {
            for (int i = 0; i < options.Length; i++)
            {
                options_text += (i + 1) + ") " + options[i].short_label;
                if (i < options.Length - 1 || is_exit_line_shown) options_text += "\n";
            }
        }
        if (is_exit_line_shown) options_text += "0) Вихід";

        displayed_text = options_text;
    }

    private static readonly Key[] option_keys = new Key[]
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    private void fn_handle_options_input()
    {
        if (Keyboard.current.digit0Key.wasPressedThisFrame
            || Keyboard.current.escapeKey.wasPressedThisFrame
            || Keyboard.current.gKey.wasPressedThisFrame)
        {
            fn_try_exit_dialogue();
            return;
        }

        var options = current_npc.steps[current_step_index].player_options;
        if (options == null) return;

        int max_index = Mathf.Min(options.Length, option_keys.Length);
        for (int i = 0; i < max_index; i++)
        {
            if (Keyboard.current[option_keys[i]].wasPressedThisFrame)
            {
                fn_select_option(i);
                return;
            }
        }
    }

    private void fn_select_option(int option_index)
    {
        var options = current_npc.steps[current_step_index].player_options;
        var opt = options[option_index];

        // Емоція обраного варіанту, або стандартний портрет гравця.
        if (img_portrait_player != null)
        {
            Sprite s = opt.portrait_emotion != null ? opt.portrait_emotion : player_portrait_sprite;
            if (s != null) img_portrait_player.sprite = s;
        }

        // Колір панелі: accent_player відповіді, а якщо він не заданий (альфа 0) - bg_color_player.
        fn_apply_panel_color(fn_resolve_accent(opt.accent_player, current_npc.bg_color_player));

        is_showing_options = false;
        fn_start_typing(opt.full_text);
    }

    ///////////////////// 🔸 ПЕРЕХІД ДО НАСТУПНОГО КРОКУ 🔸 /////////////////////
    private void fn_advance_to_next_step()
    {
        current_step_index++;

        if (current_step_index >= current_npc.steps.Length)
        {
            fn_end_dialogue();
        }
        else
        {
            fn_begin_npc_line();
        }
    }

    ///////////////////// 🔸 ВІДОБРАЖЕННЯ (UI) 🔸 /////////////////////
    private void fn_push_text_to_ui()
    {
        if (txt_dialogue_content != null)
        {
            txt_dialogue_content.text = displayed_text;
        }
    }

    // Рахує потрібну висоту панелі під ПОТОЧНИЙ текст при фіксованій ширині,
    // і розтягує панель вниз (верхній край лишається на місці завдяки
    // якорю/pivot "вгорі").
    private void fn_update_panel_size()
    {
        if (panel_rect == null || txt_dialogue_content == null) return;

        float available_width = panel_width - text_horizontal_padding;
        Vector2 preferred = txt_dialogue_content.GetPreferredValues(displayed_text, available_width, 0f);

        float new_height = Mathf.Max(panel_min_height, preferred.y + panel_vertical_padding);
        panel_rect.sizeDelta = new Vector2(panel_width, new_height);
    }

    private void fn_update_portraits()
    {
        Speaker_Public speaker = Current_speaker_public;

        if (img_portrait_npc != null)
        {
            img_portrait_npc.gameObject.SetActive(speaker == Speaker_Public.Npc);
        }

        if (img_portrait_player != null)
        {
            img_portrait_player.gameObject.SetActive(speaker == Speaker_Public.Player);
        }
    }

    // Підказка видима поки йде друк або очікується клавіша 2;
    // схована під час списку варіантів (там нумерація сама підказує, що натискати).
    private void fn_update_hint_visibility()
    {
        if (txt_dialogue_hint == null) return;

        bool should_show_hint = (is_typing || is_waiting_for_continue) && !is_showing_options;
        txt_dialogue_hint.gameObject.SetActive(should_show_hint);
    }
}
