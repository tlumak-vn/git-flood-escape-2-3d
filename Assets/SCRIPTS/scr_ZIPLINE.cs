using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

// Трос (zip line): крива з Unity Splines, по якій гравець їде з постійною швидкістю.
// Колайдерів НЕ потрібно: на старті крива розбивається на ламану (світові точки з накопиченою довжиною),
// а гравець (scr_PLAYER) щокадру перевіряє відстань своєї капсули до цієї ламаної.
// Використовується ПЕРШИЙ сплайн контейнера. Замкнені сплайни не підтримуються.
// Напрямок руху: від першого вузла до останнього (червона сфера гізмо -> зелена); is_reversed розвертає.
[RequireComponent(typeof(SplineContainer))]
public class scr_ZIPLINE : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    // Реєстр усіх тросів сцени (гравець перебирає його при перевірці зачеплення).
    public static readonly List<scr_ZIPLINE> all_ziplines = new List<scr_ZIPLINE>();

    [Header("ТРОС")]
    [Tooltip("Швидкість руху гравця по тросу, юнітів/сек (постійна, без розгону).")]
    public float speed_zipline = 6f;
    [Tooltip("false = гравець їде від першого вузла до останнього (до ЗЕЛЕНОЇ сфери гізмо). true = у зворотний бік.")]
    public bool is_reversed = false;
    [Tooltip("Вимкнений трос не зачеплює гравця.")]
    public bool is_active = true;
    [Tooltip("Пауза (сек) після відпускання (зіскок, кінець троса, перешкода), поки гравець не може зачепитись за ЦЕЙ трос знову. Інші троси і стіни зачеплюють одразу.")]
    public float timer_zipline_reload = 1f;
    [Tooltip("Запас до радіуса капсули гравця: зачеплення відбувається, коли відстань від капсули до кривої менша за (радіус капсули + grab_radius).")]
    public float grab_radius = 0.25f;

    [Header("ТОЧНІСТЬ КРИВОЇ")]
    [Tooltip("Крок вибірки кривої у метрах. Менше = точніше (і трохи більше пам'яті). 0.25 достатньо для плавних тросів.")]
    public float sample_step = 0.25f;

    private SplineContainer container;
    private Vector3[] points = new Vector3[0];   // світові точки ламаної
    private float[] cumulative = new float[0];   // накопичена довжина до кожної точки
    private float total_length = 0f;
    private Bounds bounds;
    private float grab_blocked_until = 0f;

    public float Length => total_length;

    ///////////////////// 🔸 AWAKE / ENABLE 🔸 /////////////////////
    void Awake()
    {
        container = GetComponent<SplineContainer>();
        fn_rebuild_samples();
    }

    void OnEnable()
    {
        if (!all_ziplines.Contains(this)) all_ziplines.Add(this);
    }

    void OnDisable()
    {
        all_ziplines.Remove(this);
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    // Світова позиція кривої в точці t (0..1 за параметром сплайна).
    private Vector3 fn_evaluate_world(Spline spline, float t)
    {
        var local = SplineUtility.EvaluatePosition(spline, t);
        return transform.TransformPoint(new Vector3(local.x, local.y, local.z));
    }

    // Розбиває криву на ламану. Викликається на старті; якщо трос рухався/змінювався вже в Play - викличіть вручну.
    [ContextMenu("Перебудувати вибірку кривої")]
    public void fn_rebuild_samples()
    {
        if (container == null) container = GetComponent<SplineContainer>();

        Spline spline = container != null ? container.Spline : null;
        if (spline == null || spline.Count < 2)
        {
            points = new Vector3[0];
            cumulative = new float[0];
            total_length = 0f;
            Debug.LogWarning("[scr_ZIPLINE] Трос '" + name + "': у сплайні менше двох вузлів - трос не працюватиме.", this);
            return;
        }

        // Груба вибірка для оцінки довжини (параметр t не рівномірний за довжиною, тому далі міряємо самі).
        const int coarse_count = 64;
        float estimated_length = 0f;
        Vector3 previous = fn_evaluate_world(spline, 0f);
        for (int i = 1; i <= coarse_count; i++)
        {
            Vector3 p = fn_evaluate_world(spline, i / (float)coarse_count);
            estimated_length += Vector3.Distance(previous, p);
            previous = p;
        }

        int count = Mathf.Clamp(Mathf.CeilToInt(estimated_length / Mathf.Max(sample_step, 0.02f)), 16, 4000);

        points = new Vector3[count + 1];
        cumulative = new float[count + 1];

        for (int i = 0; i <= count; i++)
        {
            points[i] = fn_evaluate_world(spline, i / (float)count);
            cumulative[i] = i == 0 ? 0f : cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        }

        total_length = cumulative[count];

        bounds = new Bounds(points[0], Vector3.zero);
        for (int i = 1; i < points.Length; i++) bounds.Encapsulate(points[i]);
    }

    // Чи може гравець зараз зачепитись (активний трос, мине пауза після відпускання).
    public bool fn_can_grab()
    {
        return is_active && points.Length > 1 && Time.time >= grab_blocked_until;
    }

    // Запускає паузу повторного зачеплення (гравець викликає при будь-якому відпусканні).
    public void fn_start_reload()
    {
        grab_blocked_until = Time.time + Mathf.Max(timer_zipline_reload, 0f);
    }

    // Квадрат відстані від точки до габаритів троса (швидка відсічка перед точним пошуком).
    public float fn_bounds_sqr_distance(Vector3 world_point)
    {
        return bounds.SqrDistance(world_point);
    }

    // Найближча точка кривої до world_point: повертає відстань до кривої і координату вздовж троса (0..Length).
    public float fn_get_nearest(Vector3 world_point, out float distance_along)
    {
        distance_along = 0f;
        float best_sqr = float.MaxValue;

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 a = points[i];
            Vector3 ab = points[i + 1] - a;
            float segment_sqr = ab.sqrMagnitude;

            float t = segment_sqr > 0.00000001f ? Mathf.Clamp01(Vector3.Dot(world_point - a, ab) / segment_sqr) : 0f;
            Vector3 closest = a + ab * t;
            float d_sqr = (world_point - closest).sqrMagnitude;

            if (d_sqr < best_sqr)
            {
                best_sqr = d_sqr;
                distance_along = cumulative[i] + Mathf.Sqrt(segment_sqr) * t;
            }
        }

        return Mathf.Sqrt(best_sqr);
    }

    // Точка на тросі на відстані distance_along від початку + напрямок кривої (у бік зростання відстані).
    public Vector3 fn_get_point_at(float distance_along, out Vector3 tangent)
    {
        int last = points.Length - 1;
        if (last < 1)
        {
            tangent = transform.forward;
            return transform.position;
        }

        float d = Mathf.Clamp(distance_along, 0f, total_length);

        // Бінарний пошук сегмента: cumulative[lo] <= d <= cumulative[lo + 1].
        int lo = 0;
        int hi = last;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (cumulative[mid] <= d) lo = mid; else hi = mid;
        }

        Vector3 a = points[lo];
        Vector3 b = points[lo + 1];
        float segment_length = cumulative[lo + 1] - cumulative[lo];
        float t = segment_length > 0.000001f ? (d - cumulative[lo]) / segment_length : 0f;

        // Згладжений напрямок: різниця сусідніх точок (менше "ламаних" поворотів на стиках сегментів).
        Vector3 smooth = points[Mathf.Min(lo + 2, last)] - points[Mathf.Max(lo - 1, 0)];
        tangent = smooth.sqrMagnitude > 0.0000001f ? smooth.normalized : (b - a).normalized;

        return Vector3.Lerp(a, b, t);
    }

    ///////////////////// 🔸 ГІЗМО 🔸 /////////////////////
    // ЧЕРВОНА сфера - звідки їде гравець (початок), ЗЕЛЕНА - куди (кінець). is_reversed міняє їх місцями.
    void OnDrawGizmos()
    {
        SplineContainer c = container != null ? container : GetComponent<SplineContainer>();
        if (c == null || c.Spline == null || c.Spline.Count < 2) return;

        Vector3 start_point = fn_evaluate_world(c.Spline, 0f);
        Vector3 end_point = fn_evaluate_world(c.Spline, 1f);

        Vector3 tail_point = is_reversed ? end_point : start_point;
        Vector3 head_point = is_reversed ? start_point : end_point;

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(tail_point, 0.25f);

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(head_point, 0.25f);
    }
}
