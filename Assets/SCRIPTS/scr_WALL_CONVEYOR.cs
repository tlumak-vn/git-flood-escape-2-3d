using UnityEngine;

// Стіна-конвеєр: гравець, що торкнувся її "лицем" під час руху, приклеюється
// і їде вздовж стіни зі швидкістю speed.
//
// ВІСЬ РУХУ обирається САМА: це локальна вісь з найбільшим розміром за
// Transform -> Scale (найдовша сторона стіни). Сторона, з якої підійшов гравець,
// не має значення ("дзеркало"): напрямок один і той самий для обох боків.
// Напрямок - в бік +осі об'єкта (зелена сфера гізмо); is_reversed розвертає його.
// Поворот стіни (Rotation) просто повертає вісь разом зі стіною.
//
// РЕЖИМ is_sticky = стіна-ЛИПУЧКА: гравець приклеюється так само, але НЕ їде, а лишається
// на тому ж місці. Пауза повторного прилипання та інерція відскоку працюють так само.
//
// СТРІЛКИ: якщо на стіні матеріал із шейдером Custom/WallConveyorArrows, скрипт передає
// йому напрямок руху, швидкість і розмір тайла - стрілки біжать так, як їде гравець.
//
// Це ЄДИНИЙ скрипт стіни.
// На об'єкті має бути звичайний (НЕ trigger) Collider (достатньо Box Collider).
public class scr_WALL_CONVEYOR : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("КОНВЕЄР")]
    [Tooltip("true = стіна-ЛИПУЧКА: гравець приклеюється, але лишається на тому самому місці (speed ігнорується). Пауза повторного прилипання та інерція відскоку працюють так само. На липучці торці теж приклеюють. Стрілки на липучці анімуються так само, як на конвеєрі: у бік ЗЕЛЕНОЇ сфери зі швидкістю speed (це лише візуал).")]
    public bool is_sticky = false;
    [Tooltip("Швидкість руху гравця вздовж стіни, юнітів/сек. Для стіни-липучки гравця не рухає - це лише швидкість анімації стрілок.")]
    public float speed = 2f;
    [Tooltip("false = гравець їде до ЗЕЛЕНОЇ сфери гізмо (бік +осі об'єкта). true = до ЧЕРВОНОЇ (протилежний бік). Для липучки так само задає напрямок поштовху інерції при відскоку.")]
    public bool is_reversed = false;
    [Tooltip("Вимкнена стіна не приклеює гравця (для майбутніх активаторів).")]
    public bool is_active = true;
    [Tooltip("Пауза (сек) після стрибка ВІД цієї стіни, поки гравець не може приклеїтись до НЕЇ знову. 0 = без паузи. Інші стіни не блокуються.")]
    public float timer_stick_reload = 1f;
    [Tooltip("Торці стіни (грані, що дивляться вздовж осі руху) гравця НЕ приклеюють: їхати вздовж такої грані нікуди. Якщо |скалярний добуток нормалі грані і осі руху| БІЛЬШИЙ за це значення - це торець. 0.5 = грані, повернуті до осі руху ближче ніж на 60 градусів.")]
    public float end_face_max_dot = 0.5f;

    [Header("ІНЕРЦІЯ ВІДСКОКУ")]
    [Tooltip("true = при стрибку ВІД цієї стіни гравець отримує поштовх (інерцію) у напрямку руху конвеєра. false = звичайний стрибок без поштовху.")]
    public bool is_inertial = true;
    [Tooltip("Сила поштовху (швидкість, юнітів/сек). Не залежить від speed стіни, її напрямку та повороту: величина завжди однакова. Вертикальна частина додається до сили стрибка (jump_force), горизонтальна - зсув убік, що поступово згасає (wall_inherit_decay у scr_PLAYER).")]
    public float inertia_force = 2f;

    [Header("СТРІЛКИ (ВІЗУАЛ)")]
    [Tooltip("НЕ обов'язкове. Скрипт передає дані матеріалу стрілок (напрямок, швидкість) через Renderer. Порожньо = береться MeshRenderer на ЦЬОМУ Ж об'єкті (для звичайного куба так і є, тож поле лишайте порожнім). Заповнюйте лише якщо видимий меш стіни лежить на ДОЧІРНЬОМУ об'єкті.")]
    public Renderer wall_renderer;
    [Tooltip("Висота одного тайла (вздовж напрямку руху) у світових юнітах. Ширина береться за пропорціями картинки, тож стрілки не розтягуються ні від Scale стіни, ні від розміру картинки.")]
    public float arrow_tile_size = 1f;
    [Tooltip("Зсув стрілок ПОПЕРЕК напрямку руху, у світових юнітах. 0 = тайл по центру стіни (текстура прив'язана до самої стіни, а не до світових координат). Додатне значення зсуває стрілки в один бік, від'ємне - в протилежний; з обох боків стіни зсув однаковий.")]
    public float arrow_offset_x = 0f;
    [Tooltip("Швидкість стрілок відносно speed: 1 = стрілки біжать з тією ж швидкістю, з якою їде гравець.")]
    public float arrow_speed_multiplier = 1f;

    [Header("ДІАГНОСТИКА")]
    [Tooltip("Коли гравець на цій стіні - раз на пів секунди пише в Console вісь руху, нормаль дотику і швидкість.")]
    public bool is_debug_log = false;
    private float next_debug_log_time = 0f;
    private float stick_blocked_until = 0f; // Time.time, до якого стіна не приклеює (після відскоку)

    private const float scale_tie_tolerance = 0.001f;

    // Передача даних у матеріал стрілок (MaterialPropertyBlock - без створення копій матеріалу).
    private MaterialPropertyBlock property_block;
    private Vector3 last_applied_scale = Vector3.zero;
    private static readonly int id_move_dir_local = Shader.PropertyToID("_MoveDirLocal");
    private static readonly int id_face_axis_local = Shader.PropertyToID("_FaceAxisLocal");
    private static readonly int id_arrow_speed = Shader.PropertyToID("_ArrowSpeed");
    private static readonly int id_arrow_tile_size = Shader.PropertyToID("_ArrowTileSize");
    private static readonly int id_arrow_offset_x = Shader.PropertyToID("_ArrowOffsetX");

    ///////////////////// 🔸 AWAKE 🔸 /////////////////////
    void Awake()
    {
        // Якщо найбільший розмір повторюється - вісь руху неоднозначна: попереджаємо.
        fn_get_longest_axes(out bool is_x, out bool is_y, out bool is_z);

        int longest_count = (is_x ? 1 : 0) + (is_y ? 1 : 0) + (is_z ? 1 : 0);
        // Для липучки без інерції вісь ні на що не впливає - попередження зайве.
        if (longest_count > 1 && (!is_sticky || is_inertial))
        {
            Vector3 scale = transform.lossyScale;
            string ties = "";
            if (is_x) ties += "X=" + Mathf.Abs(scale.x).ToString("0.###");
            if (is_y) ties += (ties.Length > 0 ? ", " : "") + "Y=" + Mathf.Abs(scale.y).ToString("0.###");
            if (is_z) ties += (ties.Length > 0 ? ", " : "") + "Z=" + Mathf.Abs(scale.z).ToString("0.###");

            Debug.LogWarning("[scr_WALL_CONVEYOR] Стіна '" + name + "': збігаються найбільші значення Transform -> Scale (" + ties
                + "). Вісь руху неоднозначна - обрано ту, що ближча до вертикалі (далі за порядком X, Y, Z). "
                + "Змініть Scale так, щоб найбільший розмір був лише один.", this);
        }

        fn_refresh_arrows();
    }

    // Зміна значень в інспекторі (в Play і в редакторі) одразу оновлює стрілки.
    void OnValidate()
    {
        if (!gameObject.scene.IsValid()) return; // не чіпаємо префаб-ассети в Project
        fn_refresh_arrows();
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    ///////////////////// 🔸 ВІСЬ РУХУ 🔸 /////////////////////

    // Які локальні осі мають НАЙБІЛЬШИЙ розмір за Transform -> Scale
    // (одна вісь - нормальний випадок; більше однієї - збіг розмірів).
    private void fn_get_longest_axes(out bool is_x, out bool is_y, out bool is_z)
    {
        Vector3 scale = transform.lossyScale;
        float size_x = Mathf.Abs(scale.x);
        float size_y = Mathf.Abs(scale.y);
        float size_z = Mathf.Abs(scale.z);
        float max_size = Mathf.Max(size_x, Mathf.Max(size_y, size_z));

        is_x = max_size - size_x < scale_tie_tolerance;
        is_y = max_size - size_y < scale_tie_tolerance;
        is_z = max_size - size_z < scale_tie_tolerance;
    }

    // Індекс локальної осі руху: 0 = X, 1 = Y, 2 = Z.
    // При збігу розмірів обирається вісь, найближча до вертикалі; далі - порядок X, Y, Z.
    private int fn_get_move_axis_index()
    {
        fn_get_longest_axes(out bool is_x, out bool is_y, out bool is_z);

        int best_index = 0;
        float best_vertical = -1f;

        if (is_x)
        {
            float v = Mathf.Abs(Vector3.Dot(transform.right, Vector3.up));
            if (v > best_vertical + 0.0001f) { best_index = 0; best_vertical = v; }
        }
        if (is_y)
        {
            float v = Mathf.Abs(Vector3.Dot(transform.up, Vector3.up));
            if (v > best_vertical + 0.0001f) { best_index = 1; best_vertical = v; }
        }
        if (is_z)
        {
            float v = Mathf.Abs(Vector3.Dot(transform.forward, Vector3.up));
            if (v > best_vertical + 0.0001f) { best_index = 2; best_vertical = v; }
        }

        return best_index;
    }

    private Vector3 fn_get_local_axis_vector(int axis_index)
    {
        if (axis_index == 0) return Vector3.right;
        if (axis_index == 1) return Vector3.up;
        return Vector3.forward;
    }

    private Vector3 fn_get_world_axis_vector(int axis_index)
    {
        if (axis_index == 0) return transform.right;
        if (axis_index == 1) return transform.up;
        return transform.forward;
    }

    // Світова вісь руху (одиничний вектор, бік +осі об'єкта).
    public Vector3 fn_get_move_axis()
    {
        return fn_get_world_axis_vector(fn_get_move_axis_index()).normalized;
    }

    // Напрямок руху у світових координатах (однаковий з обох боків стіни).
    public Vector3 fn_get_world_direction()
    {
        return fn_get_move_axis() * (is_reversed ? -1f : 1f);
    }

    ///////////////////// 🔸 ПРИЛИПАННЯ / ШВИДКІСТЬ / ІНЕРЦІЯ 🔸 /////////////////////

    // Запускає паузу "перезарядки прилипання" - викликається гравцем при стрибку ВІД цієї стіни.
    public void fn_start_stick_reload()
    {
        stick_blocked_until = Time.time + Mathf.Max(timer_stick_reload, 0f);
    }

    // Чи може гравець приклеїтись до грані з цією нормаллю. Не може, якщо триває пауза
    // після відскоку, а також на торцях (нормаль дивиться вздовж осі руху): вздовж
    // такої грані їхати нікуди.
    public bool fn_can_stick(Vector3 contact_normal)
    {
        if (Time.time < stick_blocked_until) return false;

        // Липучка нікуди не везе, тому приклеює з будь-якої грані (і з торців).
        if (is_sticky) return true;

        float along_axis = Mathf.Abs(Vector3.Dot(fn_get_move_axis(), contact_normal.normalized));
        return along_axis < end_face_max_dot;
    }

    // Швидкість конвеєра (світова). Напрямок проєктується на площину дотику,
    // щоб конвеєр не штовхав гравця вглиб стіни або від неї.
    public Vector3 fn_get_world_velocity(Vector3 contact_normal)
    {
        if (!is_active) return Vector3.zero;

        // Стіна-липучка тримає гравця на місці: швидкість завжди 0.
        Vector3 velocity = Vector3.zero;
        if (!is_sticky)
        {
            Vector3 along_surface = Vector3.ProjectOnPlane(fn_get_world_direction(), contact_normal.normalized);
            if (along_surface.sqrMagnitude < 0.0001f) return Vector3.zero;

            velocity = along_surface.normalized * speed;
        }

        if (is_debug_log && Time.time >= next_debug_log_time)
        {
            next_debug_log_time = Time.time + 0.5f;
            Debug.Log("[scr_WALL_CONVEYOR] '" + name + "' | вісь руху=" + fn_get_move_axis().ToString("F2")
                + " | нормаль дотику=" + contact_normal.ToString("F2")
                + " | швидкість=" + velocity.ToString("F2"), this);
        }

        return velocity;
    }

    // Імпульс інерції при стрибку ВІД стіни (світовий вектор).
    // Величина ЗАВЖДИ = inertia_force (не залежить від speed стіни), напрямок =
    // напрямок руху конвеєра в площині дотику. Тому сила однакова для будь-якого
    // напрямку і повороту стіни.
    public Vector3 fn_get_inertia_velocity(Vector3 contact_normal)
    {
        if (!is_active || !is_inertial) return Vector3.zero;

        Vector3 along_surface = Vector3.ProjectOnPlane(fn_get_world_direction(), contact_normal.normalized);
        if (along_surface.sqrMagnitude < 0.0001f) return Vector3.zero;

        return along_surface.normalized * Mathf.Max(inertia_force, 0f);
    }

    ///////////////////// 🔸 СТРІЛКИ (ВІЗУАЛ) 🔸 /////////////////////

    // "Великі грані" - дві грані, вздовж яких їде гравець: з двох осей, не паралельних осі руху,
    // обираємо ту, що має МЕНШИЙ розмір за Scale (нормаль великих граней іде вздовж неї).
    private int fn_get_arrow_face_axis_index(int move_index)
    {
        Vector3 scale = transform.lossyScale;
        int best_index = -1;
        float best_size = float.MaxValue;

        for (int i = 0; i < 3; i++)
        {
            if (i == move_index) continue;

            float size = Mathf.Abs(i == 0 ? scale.x : (i == 1 ? scale.y : scale.z));
            if (size < best_size - 0.0001f) { best_index = i; best_size = size; }
        }

        return best_index;
    }

    // Передає матеріалу стрілок: напрямок руху (ЛОКАЛЬНИЙ - шейдер сам враховує поворот стіни),
    // вісь великих граней, швидкість і розмір тайла. Для липучки стрілки теж біжать
    // (у бік зеленої сфери зі швидкістю speed), хоча гравця стіна не рухає.
    [ContextMenu("Оновити стрілки")]
    public void fn_refresh_arrows()
    {
        last_applied_scale = transform.lossyScale;

        Renderer target = wall_renderer != null ? wall_renderer : GetComponent<Renderer>();
        if (target == null) return;

        if (property_block == null) property_block = new MaterialPropertyBlock();
        target.GetPropertyBlock(property_block);

        int move_index = fn_get_move_axis_index();
        int face_index = fn_get_arrow_face_axis_index(move_index);

        Vector3 move_local = fn_get_local_axis_vector(move_index) * (is_reversed ? -1f : 1f);
        Vector3 face_local = fn_get_local_axis_vector(face_index);
        // Поза Play (в редакторі) стрілки стоять на місці: інакше вікна Scene/Game, що перемальовуються
        // лише від руху миші, показують "стрибки" анімації вперед/назад.
        float arrow_speed = (is_active && Application.isPlaying) ? speed * arrow_speed_multiplier : 0f;

        property_block.SetVector(id_move_dir_local, move_local);
        property_block.SetVector(id_face_axis_local, face_local);
        property_block.SetFloat(id_arrow_speed, arrow_speed);
        property_block.SetFloat(id_arrow_tile_size, Mathf.Max(arrow_tile_size, 0.01f));
        property_block.SetFloat(id_arrow_offset_x, arrow_offset_x);
        target.SetPropertyBlock(property_block);
    }

    ///////////////////// 🔸 ГІЗМО 🔸 /////////////////////

    // Гізмо (видно завжди; вимикається кнопкою Gizmos у Scene-вікні):
    // лінія вздовж осі руху через центр стіни, ЗЕЛЕНА сфера - куди їде гравець,
    // ЧЕРВОНА - звідки. Однаково дивиться з обох боків стіни.
    void OnDrawGizmos()
    {
        // У редакторі (не в Play) стежимо за зміною Scale, щоб стрілки одразу оновлювались.
        if (!Application.isPlaying && transform.lossyScale != last_applied_scale)
        {
            fn_refresh_arrows();
        }

        Vector3 scale = transform.lossyScale;
        float wall_length = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));

        Vector3 dir = fn_get_world_direction();
        Vector3 center = transform.position;
        float half_extent = wall_length * 0.5f + 0.4f; // трохи за краями стіни

        Vector3 tail_point = center - dir * half_extent;
        Vector3 head_point = center + dir * half_extent;

        // Біла лінія - конвеєр, ЖОВТА - липучка (там сфери показують напрямок інерції відскоку).
        Gizmos.color = is_sticky ? Color.yellow : Color.white;
        Gizmos.DrawLine(tail_point, head_point);

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(tail_point, 0.25f);

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(head_point, 0.25f);
    }
}
