using UnityEngine.InputSystem;
using UnityEngine;

public class script_camera : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ГРАВЕЦЬ")]
    public Transform player;
    public playercontroller player_script;
    private Rigidbody player_rb;

    [Header("СТАНДАРТНА КАМЕРА (ЗА СПИНОЮ)")]
    public Vector3 norm_offset = new Vector3(0f, 5f, -5f);
    public Vector3 norm_rotation = new Vector3(30f, 0f, 0f);
    public float transition_speed = 3f;

    [Header("РЕЖИМ ШУТЕРА")]
    public bool is_shooter_mode = false;
    public Vector3 shooter_offset = new Vector3(0f, 1.6f, 0.15f); // майже в голові гравця
    public float shooter_transition_speed = 10f; // швидкість входу в режим шутера
    public float mouse_sensitivity = 0.15f;
    public float vertical_limit = 165f; // сумарний діапазон нахилу камери (165 => від -82.5 до +82.5, ~330° по колу без гімбал-флипу)

    private float current_pitch = 0f;
    private float current_yaw = -180f;

    [Header("ЗАХИСТ КАМЕРИ ВІД СТІН")]
    public LayerMask collision_mask;
    public float camera_radius = 0.2f;
    public float min_distance_from_player = 0.3f;
    public float head_height = 1.5f;

    [Header("ПРИЦІЛ (RAYCAST)")]
    public GameObject crosshair_ui;
    public float max_aim_distance = 100f;
    public LayerMask aim_mask;
    [HideInInspector] public RaycastHit shooter_hit;
    [HideInInspector] public bool is_shooter_hit = false;

    [Header("ЗБРОЯ (VIEW MODEL У РЕЖИМІ ШУТЕРА)")]
    public Transform weapon_holder; // той самий weapon_holder, що вкладений у Player
    public Vector3 shooter_weapon_local_position = new Vector3(0.25f, -0.2f, 0.4f);
    public Vector3 shooter_weapon_local_rotation = Vector3.zero;

    private Transform weapon_holder_default_parent;
    private Vector3 weapon_holder_default_local_position;
    private Quaternion weapon_holder_default_local_rotation;

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        // Беремо Rigidbody напряму з об'єкта гравця, а не через scr_PLAYER.Rb,
        // щоб не залежати від порядку виконання Start() між скриптами
        // (scr_PLAYER.Rb гарантовано заповниться лише ПІСЛЯ scr_PLAYER.Start()).
        player_rb = player.GetComponent<Rigidbody>();

        if (player_rb == null)
        {
            Debug.LogError("[scr_CAMERA] Не знайдено Rigidbody на об'єкті player!");
        }

        current_yaw = player.eulerAngles.y;
        current_pitch = 0f;

        if (weapon_holder != null)
        {
            weapon_holder_default_parent = weapon_holder.parent;
            weapon_holder_default_local_position = weapon_holder.localPosition;
            weapon_holder_default_local_rotation = weapon_holder.localRotation;
        }

        fn_set_crosshair_visible(false);
        fn_set_cursor_state(false);
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        fn_handle_mode_switch_input();

        if (is_shooter_mode)
        {
            fn_handle_mouse_look();
            fn_shooter_raycast();
        }
    }

    ///////////////////// 🔸 FIXUPDATE 🔸 /////////////////////
    void FixedUpdate()
    {
        // Тіло гравця повертається лише по вертикальній осі (yaw), і лише в режимі шутера.
        if (is_shooter_mode)
        {
            player_rb.MoveRotation(Quaternion.Euler(0f, current_yaw, 0f));
        }
    }

    ///////////////////// 🔸 LATEUPDATE 🔸 /////////////////////
    void LateUpdate()
    {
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

    private void fn_handle_mouse_look()
    {
        Vector2 delta = Mouse.current.delta.ReadValue();

        // Mouse.delta вже враховує кадр, множити на Time.deltaTime тут не потрібно
        current_yaw += delta.x * mouse_sensitivity;
        current_pitch -= delta.y * mouse_sensitivity;
        current_pitch = Mathf.Clamp(current_pitch, -vertical_limit * 0.5f, vertical_limit * 0.5f);
    }

    ///////////////////// 🔸 ПЕРЕМИКАННЯ РЕЖИМУ 🔸 /////////////////////
    public void fn_enter_shooter_mode()
    {
        is_shooter_mode = true;
        current_yaw = player.eulerAngles.y; // синхронізуємо з поточним поворотом тіла
        fn_set_crosshair_visible(true);
        fn_set_cursor_state(true);
        fn_attach_weapon_to_camera();
    }

    public void fn_exit_shooter_mode()
    {
        is_shooter_mode = false;
        fn_set_crosshair_visible(false);
        fn_set_cursor_state(false);
        fn_detach_weapon_from_camera();
    }

    // Прив'язує зброю до КАМЕРИ (а не до тіла гравця) - тепер вона рухається
    // жорстко і синхронно з камерою, без "гуляння" під час руху/фізики гравця.
    // На влучання/урон це ніяк не впливає - той раху вже рахується від камери.
    private void fn_attach_weapon_to_camera()
    {
        if (weapon_holder == null) return;

        weapon_holder.SetParent(transform, false);
        weapon_holder.localPosition = shooter_weapon_local_position;
        weapon_holder.localRotation = Quaternion.Euler(shooter_weapon_local_rotation);
    }

    // Повертає зброю назад до гравця (третя особа / поза шутер-режимом)
    private void fn_detach_weapon_from_camera()
    {
        if (weapon_holder == null) return;

        weapon_holder.SetParent(weapon_holder_default_parent, false);
        weapon_holder.localPosition = weapon_holder_default_local_position;
        weapon_holder.localRotation = weapon_holder_default_local_rotation;
    }

    private void fn_set_cursor_state(bool is_locked)
    {
        Cursor.lockState = is_locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !is_locked;
    }

    private void fn_set_crosshair_visible(bool is_visible)
    {
        if (crosshair_ui != null) crosshair_ui.SetActive(is_visible);
    }

    ///////////////////// 🔸 ПОЗИЦІЯ / ПОВОРОТ КАМЕРИ 🔸 /////////////////////
    private void fn_update_camera_transform()
    {
        Vector3 base_offset = is_shooter_mode ? shooter_offset : norm_offset;
        Vector3 world_offset = player.rotation * base_offset;
        Vector3 desired_position = fn_avoid_wall_collision(player.position + world_offset);

        Quaternion desired_rotation = is_shooter_mode
            ? Quaternion.Euler(current_pitch, current_yaw, 0f)
            : player.rotation * Quaternion.Euler(norm_rotation);

        float lerp_speed = is_shooter_mode ? shooter_transition_speed : transition_speed;

        transform.position = Vector3.Lerp(transform.position, desired_position, lerp_speed * Time.deltaTime);
        transform.rotation = Quaternion.Lerp(transform.rotation, desired_rotation, lerp_speed * Time.deltaTime);
    }

    ///////////////////// 🔸 ЗАХИСТ ВІД СТІН 🔸 /////////////////////
    private Vector3 fn_avoid_wall_collision(Vector3 desired_position)
    {
        Vector3 head_point = player.position + Vector3.up * head_height;
        Vector3 direction = desired_position - head_point;
        float distance = direction.magnitude;

        if (distance < 0.01f) return desired_position;

        if (Physics.SphereCast(head_point, camera_radius, direction.normalized, out RaycastHit hit, distance, collision_mask))
        {
            float safe_distance = Mathf.Max(hit.distance - camera_radius, min_distance_from_player);
            return head_point + direction.normalized * safe_distance;
        }

        return desired_position;
    }

    ///////////////////// 🔸 ПРИЦІЛ (RAYCAST) 🔸 /////////////////////
    private void fn_shooter_raycast()
    {
        is_shooter_hit = Physics.Raycast(transform.position, transform.forward, out shooter_hit, max_aim_distance, aim_mask);
    }
}
