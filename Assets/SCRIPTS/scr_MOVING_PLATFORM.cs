using UnityEngine;

public class scr_MOVING_PLATFORM : MonoBehaviour
{
    [Header("Точка-ориентир (второй объект)")]
    [Tooltip("Невидимый и неосязаемый объект, к которому едет платформа")]
    [SerializeField] private Transform target;

    [Header("Настройки движения")]
    [Tooltip("Скорость в юнитах в секунду")]
    [SerializeField] private float speed = 2f;

    [Tooltip("Пауза (в секундах) на каждом конце маршрута перед разворотом")]
    [SerializeField] private float waitTimeAtEdges = 0f;

    [Tooltip("Кривая разгона/торможения. По умолчанию линейно (равномерно).")]
    [SerializeField] private AnimationCurve easing = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    [Header("Старт")]
    [Tooltip("Начинать движение сразу в сторону target. Если выключено — платформа стоит на старте до первого вызова StartMoving()")]
    [SerializeField] private bool autoStart = true;

    private Rigidbody rb;
    private Vector3 pointA; // стартовая позиция платформы
    private Vector3 pointB; // позиция target
    private float journey;  // фаза пути 0..1 (0 = в pointA, 1 = в pointB)
    private int direction = 1; // 1 = едет к target, -1 = едет обратно
    private float waitTimer;
    private bool isMoving;

    private Vector3 previousTargetPosition;

    // Зміщення платформи за останній FixedUpdate. Гравець (та інші "пасажири")
    // додають це значення до свого власного руху, щоб їхати з платформою
    // на 100% точно, без опори на фізичне тертя (яке не рятує при різкому
    // розвороті швидкості платформи на краю маршруту).
    public Vector3 FrameDelta { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError($"[MovingPlatform] На объекте '{name}' нет Rigidbody. Добавьте его и включите Is Kinematic.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        pointA = transform.position;
        previousTargetPosition = pointA;

        if (target == null)
        {
            Debug.LogWarning($"[MovingPlatform] На объекте '{name}' не назначен target — точка, куда должна ехать платформа.", this);
            enabled = false;
            return;
        }

        pointB = target.position;
        isMoving = autoStart;
    }

    private void FixedUpdate()
    {
        FrameDelta = Vector3.zero;

        if (!isMoving) return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        float distance = Vector3.Distance(pointA, pointB);
        if (distance <= 0.0001f) return;

        journey += direction * (speed / distance) * Time.fixedDeltaTime;
        journey = Mathf.Clamp01(journey);

        float t = easing.Evaluate(journey);
        Vector3 newPos = Vector3.Lerp(pointA, pointB, t);

        // MovePosition вместо прямого transform.position — физика учитывает
        // перемещение платформы за этот шаг и считает трение для объектов на ней.
        rb.MovePosition(newPos);

        FrameDelta = newPos - previousTargetPosition;
        previousTargetPosition = newPos;

        if (journey >= 1f && direction == 1)
        {
            direction = -1;
            waitTimer = waitTimeAtEdges;
        }
        else if (journey <= 0f && direction == -1)
        {
            direction = 1;
            waitTimer = waitTimeAtEdges;
        }
    }

    /// <summary>Запустить движение, если autoStart выключен</summary>
    public void StartMoving() => isMoving = true;

    /// <summary>Остановить платформу на месте</summary>
    public void StopMoving() => isMoving = false;

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (target == null) return;

        Vector3 a = Application.isPlaying ? pointA : transform.position;
        Vector3 b = target.position;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(b, 0.3f);
    }
#endif
}