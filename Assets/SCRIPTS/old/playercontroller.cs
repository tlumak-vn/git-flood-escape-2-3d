using System.Net.Http.Headers;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class playercontroller : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    // ❤️ PLAYER HEALTH ❤️
    [Header("ЗДОРОВ'Я")]
    public float health = 100f;
    public float max_health = 100f;
    public bool is_dead = false;

    // ⏩ PLAYER MOVEMENT ⏩
    [Header("ПЕРЕМІЩЕННЯ")]
    public float speed = 7.1f;
    private bool is_grounded = false;
    public bool allowed_sprint = true;

    [Header("СТРИБОК")]
    public float jump_force = 3.5f;
    public float double_jump_force = 3.5f;
    public bool is_allowed_double_jump = true;
    public float double_tap_interval = 0.8f;
    private bool is_double_jump_ready = false;
    private float last_jump_press_time = -10f;

    // 🫁💧 PLAYER OXY 🫁💧
    [Header("КИСЕНЬ")]
    public float oxygen = 100f;
    public float max_oxygen = 100f;

    // 🖥️ UI 🖥️
    [Header("UI")]
    public TMP_Text txt_hp;
    public TMP_Text txt_oxygen;

    // ⚙️ SYSTEM ⚙️
    private Vector3 checkpoint_position;
    private Rigidbody rb;

    public Rigidbody Rb => rb;
    public bool Is_grounded => is_grounded;

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        checkpoint_position = transform.position;
        fn_update_ui();
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        fn_handle_jump_input();
        // if (Keyboard.current.spaceKey.wasPressedThisFrame && is_grounded)
        // {
        //     rb.AddForce(Vector3.up * jump_force, ForceMode.Impulse);
        //     is_grounded = false;
        // }

        if (!is_dead && health <= 0f)
        {
            fn_player_die();
        }

        fn_update_ui();
        if (transform.position.y < -20)
        {
            fn_resp_at_checkpoint();
        }
    }

    ///////////////////// 🔸 FIXUPDATE 🔸 /////////////////////
    void FixedUpdate()
    {
        fn_movement();
        // 🔸 MOVEMENT 🔸
        // float x = 0f, z = 0f;
        // if (Keyboard.current.aKey.isPressed) x += 1f;
        // if (Keyboard.current.dKey.isPressed) x -= 1f;
        // if (Keyboard.current.wKey.isPressed) z -= 1f;
        // if (Keyboard.current.sKey.isPressed) z += 1f;

        // Vector3 dir = new Vector3(x, 0f, z).normalized;
        // float currentSpeed = speed;
        // if (allowed_sprint && is_grounded)
        // {
        //     currentSpeed = Keyboard.current.leftShiftKey.isPressed ? speed * 3f : speed;
        // }
        // rb.MovePosition(rb.position + dir * currentSpeed * Time.fixedDeltaTime);
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 COLLISION 🔸 /////////////////////
    ////////////////////////////////////////////////////////////
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("tag_ground"))
        {
            is_grounded = true;
            allowed_sprint = true;
        }
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 CHECKPOINT 🔸 /////////////////////
    public void fn_set_checkpoint(Vector3 position)
    {
        checkpoint_position = position;
    }

    public void fn_resp_at_checkpoint()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.position = checkpoint_position;
        is_grounded = false;
    }

    public void fn_player_die()
    {
        if (is_dead) return;
        is_dead = true;

        Debug.Log("[scr_PLAYER] Игрок утонул!");
        fn_resp_at_checkpoint();

        health = max_health;
        oxygen = max_oxygen;
        is_dead = false;
    }

    ///////////////////// 🔸 UI 🔸 /////////////////////
    private void fn_update_ui()
    {
        if (txt_hp != null)
            txt_hp.text = "HP " + Mathf.CeilToInt(health);

        if (txt_oxygen != null)
            txt_oxygen.text = "OXY " + Mathf.CeilToInt(oxygen);
    }

    ///////////////////// 🔸 MOVEMENT 🔸 /////////////////////
    private void fn_handle_jump_input()
    {
        if (!Keyboard.current.spaceKey.wasPressedThisFrame) return;
        float time_since_last_press = Time.time - last_jump_press_time;

        if (is_grounded)
        {
            fn_apply_jump(jump_force);
            is_grounded = false;
            is_double_jump_ready = true;

        }
        else if (is_allowed_double_jump && is_double_jump_ready && time_since_last_press <= double_tap_interval)
        {
            fn_apply_jump(double_jump_force);
            is_double_jump_ready = false;
        }
        last_jump_press_time = Time.time;
    }
    private void fn_apply_jump(float force)
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * force, ForceMode.Impulse);
    }

    private void fn_movement()
    {
        float x = 0f, z = 0f;
        if (Keyboard.current.aKey.isPressed) x -= 1f;
        if (Keyboard.current.dKey.isPressed) x += 1f;
        if (Keyboard.current.wKey.isPressed) z += 1f;
        if (Keyboard.current.sKey.isPressed) z -= 1f;

        Vector3 input_dir = new Vector3(x, 0f, z).normalized;
        Vector3 forward = transform.forward; forward.y = 0f; forward.Normalize();
        Vector3 right = transform.right; right.y = 0f; right.Normalize();
        Vector3 move_dir = (right * input_dir.x + forward * input_dir.z);
        if (move_dir.sqrMagnitude > 1f) move_dir.Normalize();

        float current_speed = speed;
        if (allowed_sprint && is_grounded)
        {
            current_speed = Keyboard.current.leftShiftKey.isPressed ? speed * 2f : speed;
        }

        rb.MovePosition(rb.position + move_dir * current_speed * Time.fixedDeltaTime);
    }
}

