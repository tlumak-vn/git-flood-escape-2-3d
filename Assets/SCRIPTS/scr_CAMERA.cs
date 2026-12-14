using UnityEngine;
using UnityEngine.InputSystem;

public class scr_CAMERA : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ГРАВЕЦЬ")]
    public Transform player;
    public scr_PLAYER player_script;

    [Header("КАМЕРА ЗА ПЛЕЧЕМ (OVER-THE-SHOULDER, ОБИДВА РЕЖИМИ)")]
    [Tooltip("Зміщення точки прицілювання відносно гравця, в координатах камери: X - вправо, Y - вгору. Через це гравець на екрані опиняється лівіше/нижче центру, а прицільна точка лишається рівно по центру.")]
    public Vector2 aim_pivot_offset = new Vector2(0.5f, 1.5f);
    public float camera_distance = 3f;
    public float min_camera_distance = 1f;
    public float max_camera_distance = 6f;
    public float zoom_speed = 3f;
    public float transition_speed = 8f;

    // "Сирі" цільові кути - миттєво оновлюються від дельти миші, без жодного
    // згладжування. Використовуються тільки як ціль для smoothed-значень нижче.
    private float target_pitch = 0f;
    private float target_yaw = 0f;

    // Згладжені кути - САМЕ вони йдуть у Quaternion.Euler(...) для фінального
    // повороту камери. Згладжуємо ЧИСЛА pitch/yaw окремо (а не готовий
    // Quaternion через Lerp) - це прибирає дрож миші так само плавно, як
    // і раніше, але БЕЗ паразитного крену горизонту.
    private float current_pitch = 0f;
    private float current_yaw = 0f;
    public float look_smoothing_speed = 20f;

    [Header("ВІЛЬНИЙ ОГЛЯД")]
    [Tooltip("Тепер завжди активний з самого старту гри, без клавіш/перемикачів. Не впливає на напрямок тіла гравця поза режимом шутера.")]
    public float mouse_sensitivity = 0.15f;
    [Tooltip("Наскільки низько можна докрутити камеру (майже прямо вниз). Від'ємне значення.")]
    public float pitch_limit_down = -85f;
    [Tooltip("Наскільки високо можна докрутити камеру - навмисне 'сліпе пляма' зверху, щоб не перевернути огляд.")]
    public float pitch_limit_up = 60f;

    [Header("РЕЖИМ ШУТЕРА (ВІД 1-ОЇ ОСОБИ)")]
    public bool is_shooter_mode = false;
    public Vector3 shooter_offset = new Vector3(0f, 1.6f, 0.15f); // майже в голові гравця
    public float shooter_transition_speed = 12f; // швидкий вхід у в 1-шу особу
    public float head_height = 1.5f; // для захисту камери від стін саме в шутер-режимі

    [Header("ЗАХИСТ КАМЕРИ ВІД СТІН")]
    public LayerMask collision_mask;
    public float camera_radius = 0.2f;
    public float min_distance_from_pivot = 0.3f;

    [Header("ПРИЦІЛ (RAYCAST + UI)")]
    public GameObject crosshair_ui;
    public float max_aim_distance = 100f;
    public LayerMask aim_mask;
    [HideInInspector] public RaycastHit shooter_hit;
    [HideInInspector] public bool is_shooter_hit = false;

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        target_yaw = player.eulerAngles.y;
        current_yaw = target_yaw;
        target_pitch = 0f;
        current_pitch = 0f;

        if (player_script == null)
        {
            Debug.LogError("[scr_CAMERA] Не призначено player_script!");
        }

        fn_set_crosshair_visible(false);

        // Вільний огляд вимагає заблокованого курсору, інакше миша "втече" з вікна гри.
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        // Поки відкрите радіальне меню/діалог (is_look_locked) - камера не реагує
        // на мишу / коліщатко / ПКМ (курсор в цей час зайнятий UI).
        // Камера при цьому ЗАМИРАЄ на місці, а рух гравця (в меню) рахується
        // відносно цієї замороженої камери.
        if (!scr_GAME_MANAGER.is_look_locked)
        {
            // Якщо ПКМ відпустили під час меню/діалогу - подія "відпущено"
            // пропала, тому виходимо з шутера вручну (інакше камера застряє).
            if (is_shooter_mode && !Mouse.current.rightButton.isPressed)
            {
                fn_exit_shooter_mode();
            }

            fn_handle_mode_switch_input();
            fn_handle_zoom_input();
            fn_handle_mouse_look();
        }

        if (is_shooter_mode)
        {
            fn_shooter_raycast();
        }
    }

    ///////////////////// 🔸 LATEUPDATE 🔸 /////////////////////
    void LateUpdate()
    {
        fn_smooth_look_angles();

        if (player_script != null)
        {
            // Камера ЗАВЖДИ повідомляє гравцю свій горизонтальний напрямок -
            // потрібно для розрахунку напрямку руху WASD відносно камери.
            player_script.fn_set_camera_yaw(current_yaw);

            if (is_shooter_mode)
            {
                // В шутері тіло примусово синхронізується з камерою.
                player_script.fn_set_target_yaw(current_yaw);
            }
        }

        fn_update_camera_transform();
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 ВХІД 🔸 /////////////////////
    private void fn_handle_mode_switch_input()
    {
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            fn_enter_shooter_mode();
        }
        else if (Mouse.current.rightButton.wasReleasedThisFrame)
        {
            fn_exit_shooter_mode();
        }
    }

    private void fn_handle_zoom_input()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Approximately(scroll, 0f)) return;

        // Знак підбирай на смак, якщо зум здасться "перевернутим" на твоїй мишці/ОС.
        camera_distance -= Mathf.Sign(scroll) * zoom_speed * Time.deltaTime * Mathf.Abs(scroll);
        camera_distance = Mathf.Clamp(camera_distance, min_camera_distance, max_camera_distance);
    }

    private void fn_handle_mouse_look()
    {
        Vector2 delta = Mouse.current.delta.ReadValue();

        target_yaw += delta.x * mouse_sensitivity;
        target_pitch -= delta.y * mouse_sensitivity;
        target_pitch = Mathf.Clamp(target_pitch, pitch_limit_down, pitch_limit_up);
    }

    // Наближає ЧИСЛА current_pitch/current_yaw до target_pitch/target_yaw -
    // саме це дає плавність без крену (на відміну від Lerp готового Quaternion).
    private void fn_smooth_look_angles()
    {
        float t = look_smoothing_speed * Time.deltaTime;
        current_yaw = Mathf.Lerp(current_yaw, target_yaw, t);
        current_pitch = Mathf.Lerp(current_pitch, target_pitch, t);
    }

    ///////////////////// 🔸 ПЕРЕМИКАННЯ РЕЖИМУ 🔸 /////////////////////
    public void fn_enter_shooter_mode()
    {
        is_shooter_mode = true;
        target_yaw = player.eulerAngles.y;
        current_yaw = target_yaw; // без цього камера "доганяла" б нове значення через плавне згладжування
        fn_set_crosshair_visible(true);
    }

    public void fn_exit_shooter_mode()
    {
        is_shooter_mode = false;
        fn_set_crosshair_visible(false);

        if (player_script != null)
        {
            player_script.fn_release_yaw_control();
        }
    }

    private void fn_set_crosshair_visible(bool is_visible)
    {
        if (crosshair_ui != null) crosshair_ui.SetActive(is_visible);
    }

    ///////////////////// 🔸 ПОЗИЦІЯ / ПОВОРОТ КАМЕРИ 🔸 /////////////////////
    private void fn_update_camera_transform()
    {
        Quaternion look_rotation = Quaternion.Euler(current_pitch, current_yaw, 0f);
        Quaternion yaw_only_rotation = Quaternion.Euler(0f, current_yaw, 0f);

        Vector3 desired_position;
        Vector3 pivot_point;
        float lerp_speed;

        if (is_shooter_mode)
        {
            // Від 1-ої особи: камера майже в голові гравця, обертається на
            // 360 разом з поглядом (тіло примусово повторює камеру).
            pivot_point = player.position + Vector3.up * head_height;
            desired_position = player.position + yaw_only_rotation * shooter_offset;
            lerp_speed = shooter_transition_speed;
        }
        else
        {
            // Від 3-ої особи, "за плечем": точка прицілювання зміщена
            // вправо-вгору від гравця, У КООРДИНАТАХ КАМЕРИ (current_yaw).
            Vector3 pivot_local_offset = new Vector3(aim_pivot_offset.x, aim_pivot_offset.y, 0f);
            Vector3 aim_pivot = player.position + yaw_only_rotation * pivot_local_offset;
            Vector3 look_direction = look_rotation * Vector3.forward;

            pivot_point = aim_pivot;
            desired_position = aim_pivot - look_direction * camera_distance;
            lerp_speed = transition_speed;
        }

        desired_position = fn_avoid_wall_collision(pivot_point, desired_position);

        // Позицію камери згладжуємо (Lerp), а ПОВОРОТ застосовуємо напряму -
        // це прибирає паразитний крен горизонту.
        transform.position = Vector3.Lerp(transform.position, desired_position, lerp_speed * Time.deltaTime);
        transform.rotation = look_rotation;
    }

    ///////////////////// 🔸 ЗАХИСТ ВІД СТІН 🔸 /////////////////////
    private Vector3 fn_avoid_wall_collision(Vector3 pivot_point, Vector3 desired_position)
    {
        Vector3 direction = desired_position - pivot_point;
        float distance = direction.magnitude;

        if (distance < 0.01f) return desired_position;

        if (Physics.SphereCast(pivot_point, camera_radius, direction.normalized, out RaycastHit hit, distance, collision_mask))
        {
            float safe_distance = Mathf.Max(hit.distance - camera_radius, min_distance_from_pivot);
            return pivot_point + direction.normalized * safe_distance;
        }

        return desired_position;
    }

    ///////////////////// 🔸 ПРИЦІЛ (RAYCAST) 🔸 /////////////////////
    private void fn_shooter_raycast()
    {
        is_shooter_hit = Physics.Raycast(transform.position, transform.forward, out shooter_hit, max_aim_distance, aim_mask);
    }
}
