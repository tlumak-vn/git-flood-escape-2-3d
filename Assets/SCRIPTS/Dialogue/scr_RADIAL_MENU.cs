using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Універсальне радіальне меню (у стилі Blender Shift+S) - не завʼязане
// жорстко на звуки/діалог, просто приймає список назв пунктів + callback,
// який викликається з індексом обраного пункту при виборі.
// Блокує ТІЛЬКИ камеру/мишу/зброю (is_look_locked). Рух гравця НЕ блокується.
public class scr_RADIAL_MENU : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    public static scr_RADIAL_MENU box_scr_radial_menu;

    [Header("UI ПОСИЛАННЯ")]
    public RectTransform menu_root; // порожня панель під Canvas, спочатку неактивна
    public GameObject slot_prefab;  // префаб: Image (фон/підсвітка) + дочірній TMP_Text

    [Header("НАЛАШТУВАННЯ")]
    public float radius = 150f;
    public float dead_zone_radius = 20f; // мертва зона в центрі - нічого не підсвічується
    public Color normal_color = new Color(1f, 1f, 1f, 0.6f);
    public Color highlight_color = Color.white;

    private List<GameObject> spawned_slots = new List<GameObject>();
    private List<Image> slot_images = new List<Image>();
    private System.Action<int> on_selected_callback;

    private bool is_open = false;
    private bool just_opened = false; // захист від закриття тим самим натисканням G, яким меню відкрили
    private int hovered_index = -1;
    private int item_count = 0;

    ///////////////////// 🔸 AWAKE 🔸 /////////////////////
    void Awake()
    {
        box_scr_radial_menu = this;

        if (menu_root != null)
        {
            menu_root.gameObject.SetActive(false);
        }
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        if (!is_open) return;

        fn_update_hover();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            fn_close(true);
            just_opened = false;
            return;
        }

        // Ігноруємо G/Esc САМЕ в той кадр, коли меню було відкрито - інакше
        // те ж саме натискання G, яким меню відкрили, миттєво закриє його назад.
        if (!just_opened && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.gKey.wasPressedThisFrame))
        {
            fn_close(false);
        }

        just_opened = false;
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    // Відкриває меню з довільною кількістю пунктів. callback викликається
    // РІВНО ОДИН РАЗ з індексом обраного пункту, тільки якщо вибір відбувся
    // (клік ЛКМ по сектору, не Esc/G).
    public void fn_open(List<string> labels, System.Action<int> callback)
    {
        if (labels == null || labels.Count == 0) return;
        if (is_open) fn_close(false); // про всяк випадок - скидаємо попередній стан

        on_selected_callback = callback;
        item_count = labels.Count;
        hovered_index = -1;

        fn_spawn_slots(labels);

        menu_root.gameObject.SetActive(true);
        is_open = true;
        just_opened = true;

        // Блокуємо ЛИШЕ камеру/мишу/зум/ПКМ/зброю. is_move_locked не чіпаємо -
        // гравець може бігти/стрибати з відкритим меню.
        scr_GAME_MANAGER.is_look_locked = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Mouse.current.WarpCursorPosition(new Vector2(Screen.width / 2f, Screen.height / 2f));
    }

    public void fn_close(bool invoke_selection)
    {
        if (!is_open) return;

        int selected_index = hovered_index;
        System.Action<int> callback_to_invoke = on_selected_callback;

        fn_clear_slots();
        menu_root.gameObject.SetActive(false);
        is_open = false;
        hovered_index = -1;
        on_selected_callback = null;

        scr_GAME_MANAGER.is_look_locked = false;
        scr_GAME_MANAGER.last_ui_close_frame = Time.frameCount;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Callback викликаємо ОСТАННІМ, вже після повного скидання власного
        // стану меню - якщо callback сам заблокує ввід (відкриє діалог),
        // це рішення не буде "затерте" нашим розблокуванням вище.
        if (invoke_selection && selected_index >= 0 && callback_to_invoke != null)
        {
            callback_to_invoke(selected_index);
        }
    }

    private void fn_spawn_slots(List<string> labels)
    {
        fn_clear_slots();

        float angle_step = 360f / labels.Count;

        for (int i = 0; i < labels.Count; i++)
        {
            GameObject slot = Instantiate(slot_prefab, menu_root);
            RectTransform rect = slot.GetComponent<RectTransform>();

            // 0° - вгору, далі за годинниковою стрілкою (стандартно для радіальних меню).
            float angle_rad = (i * angle_step) * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Sin(angle_rad) * radius, Mathf.Cos(angle_rad) * radius);
            rect.anchoredPosition = pos;

            TMP_Text label_text = slot.GetComponentInChildren<TMP_Text>();
            if (label_text != null) label_text.text = labels[i];

            Image slot_image = slot.GetComponent<Image>();
            if (slot_image != null) slot_image.color = normal_color;

            spawned_slots.Add(slot);
            slot_images.Add(slot_image);
        }
    }

    private void fn_clear_slots()
    {
        foreach (GameObject slot in spawned_slots)
        {
            if (slot != null) Destroy(slot);
        }

        spawned_slots.Clear();
        slot_images.Clear();
    }

    private void fn_update_hover()
    {
        Vector2 mouse_pos = Mouse.current.position.ReadValue();
        Vector2 center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 direction = mouse_pos - center;

        int new_hovered_index = -1;

        if (direction.magnitude >= dead_zone_radius && item_count > 0)
        {
            float angle_deg = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            if (angle_deg < 0f) angle_deg += 360f;

            float angle_step = 360f / item_count;
            new_hovered_index = Mathf.RoundToInt(angle_deg / angle_step) % item_count;
        }

        if (new_hovered_index != hovered_index)
        {
            hovered_index = new_hovered_index;
            fn_refresh_slot_colors();
        }
    }

    private void fn_refresh_slot_colors()
    {
        for (int i = 0; i < slot_images.Count; i++)
        {
            if (slot_images[i] == null) continue;
            slot_images[i].color = (i == hovered_index) ? highlight_color : normal_color;
        }
    }
}
