using UnityEngine;

public class scr_PLAYER_ANIMATOR : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ПОСИЛАННЯ")]
    public scr_PLAYER player_script;
    public Animator animator;

    [Header("НАЗВИ ПАРАМЕТРІВ ANIMATOR")]
    public string param_speed = "speed";
    public string param_velocity_x = "velocity_x";
    public string param_velocity_z = "velocity_z";
    public string param_vertical_velocity = "vertical_velocity";
    public string param_is_grounded = "is_grounded";
    public string param_jump_trigger = "jump";
    public string param_did_jump = "did_jump";
    [Tooltip("Необов'язковий Bool-параметр 'на стіні'. Якщо в Animator Controller такого параметра немає - просто ігнорується (без помилок у консолі).")]
    public string param_is_on_wall = "is_on_wall";
    private bool has_is_on_wall_param = false;

    [Tooltip("Необов'язкові Bool-параметри троса: is_on_zipline (гравець на тросі) і zip_grip_hands (true = тримається руками, false = стоїть ногами). Якщо в контролері їх нема - ігноруються.")]
    public string param_is_on_zipline = "is_on_zipline";
    public string param_zip_grip_hands = "zip_grip_hands";
    private bool has_is_on_zipline_param = false;
    private bool has_zip_grip_hands_param = false;

    [Header("ЗАХИСТ МОДЕЛІ ВІД 'ПРОВАЛУ' ПІД ЧАС АНІМАЦІЇ")]
    [Tooltip("Щокадру (в LateUpdate) повертає локальну позицію моделі на стартову. Прибирає зсув моделі вниз/убік, який клип (root motion / корінь у кліпі) накладає на об'єкт з Animator. Капсула CharacterController при цьому не чіпається.")]
    public bool is_model_position_locked = true;
    private Vector3 model_start_local_position;

    private bool was_grounded_last_frame = true;

    [Header("ЗАХИСТ ВІД ДРИЖАННЯ IS_GROUNDED")]
    public float airborne_confirm_time = 0.02f;
    private float airborne_timer = 0f;

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        if (player_script == null)
        {
            Debug.LogError("[scr_PLAYER_ANIMATOR] Не призначено player_script!");
        }

        if (animator == null)
        {
            Debug.LogError("[scr_PLAYER_ANIMATOR] Не призначено animator!");
            return;
        }

        // Стартова локальна позиція моделі - до неї повертаємо її в LateUpdate.
        model_start_local_position = animator.transform.localPosition;

        // Захист: якщо Animator висить на самому PLAYER (а не на дочірній моделі),
        // фіксувати позицію НЕ можна - це зламало б рух гравця.
        if (player_script != null && animator.transform == player_script.transform)
        {
            is_model_position_locked = false;
            Debug.LogWarning("[scr_PLAYER_ANIMATOR] Animator стоїть на самому PLAYER - фіксацію позиції моделі вимкнено.");
        }

        // Перевіряємо ОДИН раз, чи існує параметр is_on_wall в Animator Controller.
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type != AnimatorControllerParameterType.Bool) continue;

            if (p.name == param_is_on_wall) has_is_on_wall_param = true;
            else if (p.name == param_is_on_zipline) has_is_on_zipline_param = true;
            else if (p.name == param_zip_grip_hands) has_zip_grip_hands_param = true;
        }
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        if (player_script == null || animator == null) return;

        fn_update_animator_parameters();
        fn_check_jump_trigger();
    }

    ///////////////////// 🔸 LATEUPDATE 🔸 /////////////////////
    void LateUpdate()
    {
        if (!is_model_position_locked || animator == null) return;

        // Animator вже обчислив кадр - скасовуємо будь-який зсув кореня моделі.
        animator.transform.localPosition = model_start_local_position;
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    private void fn_update_animator_parameters()
    {
        animator.SetFloat(param_speed, player_script.Current_horizontal_speed);
        animator.SetFloat(param_velocity_x, player_script.Local_velocity_x);
        animator.SetFloat(param_velocity_z, player_script.Local_velocity_z);
        animator.SetFloat(param_vertical_velocity, player_script.Vertical_velocity);
        animator.SetBool(param_is_grounded, player_script.Is_grounded);
        animator.SetBool(param_did_jump, player_script.Did_jump_from_ground);

        if (has_is_on_wall_param)
        {
            animator.SetBool(param_is_on_wall, player_script.Is_on_wall);
        }

        if (has_is_on_zipline_param)
        {
            animator.SetBool(param_is_on_zipline, player_script.Is_on_zipline);
        }

        if (has_zip_grip_hands_param)
        {
            animator.SetBool(param_zip_grip_hands, player_script.Zip_grip_hands);
        }
    }

    private void fn_check_jump_trigger()
    {
        bool is_grounded_now = player_script.Is_grounded;

        if (is_grounded_now)
        {
            if (!was_grounded_last_frame)
            {
                animator.ResetTrigger(param_jump_trigger);
            }

            airborne_timer = 0f;
            was_grounded_last_frame = true;
            return;
        }

        airborne_timer += Time.deltaTime;

        if (was_grounded_last_frame && airborne_timer >= airborne_confirm_time)
        {
            animator.SetTrigger(param_jump_trigger);
            was_grounded_last_frame = false;
        }
    }
}
