using UnityEngine;

public abstract class scr_wpn_BASE : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("ХАРАКТЕРИСТИКИ ЗБРОЇ")]
    public string weapon_name = "Weapon";
    public float damage = 10f;
    public float range = 50f;
    public float fire_rate = 0.4f;
    public float reload_time = 1.5f;
    public int mag_capacity = 10;
    public int ammo_max = 100;
    public bool is_autoreload = true;

    [Header("ПОСИЛАННЯ")]
    public Transform muzzle_point; // дочірній об'єкт САМЕ цієї зброї (вкладеної в weapon_holder на PLAYER)
    public LayerMask hit_mask;

    [Header("ТРАСЕР (ВІЗУАЛ ПОСТРІЛУ)")]
    public bool is_tracer_enabled = true;
    public Color tracer_color = Color.yellow;
    public float tracer_width = 0.02f;
    public float tracer_duration = 0.03f;

    protected int ammo_current;
    protected bool is_reloading = false;
    protected float next_fire_time = 0f;
    protected float reload_end_time = 0f;
    protected Transform aim_source; // камера - джерело напрямку прицілу (центр екрана)

    public int Ammo_current => ammo_current;
    public int Ammo_max => ammo_max;
    public int Mag_capacity => mag_capacity;
    public bool Is_reloading => is_reloading;

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 UNITY EVENTS 🔸 ///////////////////
    ////////////////////////////////////////////////////////////

    protected virtual void Awake()
    {
        ammo_current = mag_capacity;
    }

    protected virtual void Update()
    {
        if (is_reloading && Time.time >= reload_end_time)
        {
            fn_finish_reload();
        }

        if (!is_reloading && ammo_current <= 0 && is_autoreload)
        {
            fn_start_reload();
        }
    }

    protected virtual void OnDisable()
    {
        if (is_reloading)
        {
            is_reloading = false;
        }
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    public void fn_set_aim_source(Transform source)
    {
        aim_source = source;
    }

    // Викликається ЛИШЕ з scr_wpn_INVENTORY, і ЛИШЕ поки активний режим
    // шутера (перевірка на рівні інвентаря) - тут додаткова перевірка
    // не потрібна, вона б лише дублювала відповідальність.
    public abstract void fn_try_fire(bool is_trigger_pressed_this_frame, bool is_trigger_held);

    protected bool fn_can_fire()
    {
        return !is_reloading && ammo_current > 0 && Time.time >= next_fire_time;
    }

    protected void fn_shoot()
    {
        if (!fn_can_fire()) return;

        ammo_current--;
        next_fire_time = Time.time + fire_rate;

        // Урон рахуємо СТРОГО по променю від камери (центр екрана / точка прицілу).
        Vector3 origin = aim_source != null ? aim_source.position : muzzle_point.position;
        Vector3 direction = aim_source != null ? aim_source.forward : muzzle_point.forward;

        Vector3 tracer_end_point = origin + direction * range;

        if (Physics.Raycast(origin, direction, out RaycastHit hit, range, hit_mask))
        {
            tracer_end_point = hit.point;

            scr_dmg_ENEMY target = hit.collider.GetComponent<scr_dmg_ENEMY>();
            if (target != null)
            {
                target.fn_take_damage(damage);
            }
        }

        // Трасер малюється візуально від ІНДИВІДУАЛЬНОЇ точки дула цієї зброї
        // до точки прицілу/влучання - фізичний промінь урону при цьому все
        // одно йде від камери (див. вище).
        fn_spawn_tracer(muzzle_point.position, tracer_end_point);
    }

    private void fn_spawn_tracer(Vector3 start_point, Vector3 end_point)
    {
        if (!is_tracer_enabled) return;

        GameObject tracer_obj = new GameObject("BulletTracer");
        LineRenderer line = tracer_obj.AddComponent<LineRenderer>();

        line.material = new Material(Shader.Find("Sprites/Default"));
        line.startColor = tracer_color;
        line.endColor = tracer_color;
        line.startWidth = tracer_width;
        line.endWidth = tracer_width;
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.SetPosition(0, start_point);
        line.SetPosition(1, end_point);

        Destroy(tracer_obj, tracer_duration);
    }

    public void fn_start_reload()
    {
        if (is_reloading) return;
        if (ammo_current >= mag_capacity) return;
        if (ammo_max <= 0) return;

        is_reloading = true;
        reload_end_time = Time.time + reload_time;
    }

    protected void fn_finish_reload()
    {
        int needed = mag_capacity - ammo_current;
        int take = Mathf.Min(needed, ammo_max);

        ammo_current += take;
        ammo_max -= take;
        is_reloading = false;
    }
}
