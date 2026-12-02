using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class TrainMotion : MonoBehaviour
{
    [Header("Scrolling scenery (cruise + braking)")]
    [SerializeField] Transform[] loopingScenery;
    TrailRenderer[] trails;
    [SerializeField] Vector3 scrollDirection = Vector3.back; //direction the world moves (opposite train travel)
    [SerializeField] float wrapDistance = 80f;
    [SerializeField] float cruiseSpeed = 40f;

    [Header("Level")]
    [SerializeField] Rigidbody levelRb;        //kinematic Rigidbody on LevelRoot
    [SerializeField] float brakeDuration = 20f;

    [Header("Audio")]
    [SerializeField] AudioSource trainLoop;
    [SerializeField] AudioSource brakeSfx;

    public UnityEvent onBrakeStarted;
    public UnityEvent onStopped;               //enable enemies, doors, music, etc.

    public float Speed01 { get; private set; } = 1f;
    public bool Stopped { get; private set; }
    public Vector3 ScrollDir => dir;
    public float CurrentSpeed => cruiseSpeed * Speed01;

    Vector3 dir;
    Vector3 finalPos;      //LevelRoot's authored position
    float brakeT;
    bool braking;
    Rigidbody[] props;
    bool[] wasKinematic;

    void Awake()
    {
        dir = scrollDirection.normalized;
        finalPos = levelRb.position;           //where the level is built
        FreezeProps();  
        levelRb.gameObject.SetActive(false);   //hidden until the event
        trails = new TrailRenderer[loopingScenery.Length];
        for (int i = 0; i < loopingScenery.Length; i++)
            trails[i] = loopingScenery[i].GetComponentInChildren<TrailRenderer>();
    }

    void Start()
    {
        StartCoroutine(BrakeCoroutine());
    }

    void Update()
    {
        if (braking && !Stopped)
        {
            brakeT += Time.deltaTime;
            float u = Mathf.Clamp01(brakeT / brakeDuration);
            Speed01 = 1f - u;                  //linear = constant deceleration

            if (u >= 1f)
            {
                Stopped = true;
                Speed01 = 0f;
                if (trainLoop) trainLoop.Stop();
                ReleaseProps();
                onStopped?.Invoke();
            }
        }

        //scenery
        Vector3 step = dir * (cruiseSpeed * Speed01 * Time.deltaTime);
        for (int i = 0; i < loopingScenery.Length; i++)
        {
            Transform item = loopingScenery[i];
            item.position += step;

            if (Vector3.Dot(item.position - transform.position, dir) > wrapDistance)
            {
                var trail = trails[i];
                if (trail) trail.emitting = false;

                item.position -= dir * wrapDistance * 2f;

                if (trail)
                {
                    trail.Clear();
                    trail.emitting = true;
                }
            }
        }

        if (trainLoop && !Stopped)
        {
            trainLoop.pitch = Mathf.Lerp(0.6f, 1.1f, Speed01);
            trainLoop.volume = Mathf.Lerp(0.3f, 1f, Speed01);
        }
    }

    void FixedUpdate()
    {
        if (!braking) return;

        //distance still to travel = (v0 * T / 2) * (1 - u)^2
        float u = Mathf.Clamp01(brakeT / brakeDuration);
        float remaining = cruiseSpeed * brakeDuration * 0.5f * (1f - u) * (1f - u);
        levelRb.MovePosition(finalPos - dir * remaining);
    }

    public void BeginBraking()
    {
        if (braking) return;
        braking = true;

        float startOffset = cruiseSpeed * brakeDuration * 0.5f;
        levelRb.position = finalPos - dir * startOffset;
        levelRb.transform.position = levelRb.position;   //so it's correct on the frame it activates
        levelRb.gameObject.SetActive(true);

        if (brakeSfx) brakeSfx.Play();
        onBrakeStarted?.Invoke();
    }

    void FreezeProps()
    {
        var all = levelRb.GetComponentsInChildren<Rigidbody>(true); //true = include inactive
        var list = new System.Collections.Generic.List<Rigidbody>();
        foreach (var rb in all)
            if (rb != levelRb) list.Add(rb);

        props = list.ToArray();
        wasKinematic = new bool[props.Length];

        for (int i = 0; i < props.Length; i++)
        {
            wasKinematic[i] = props[i].isKinematic;   //remember what was already kinematic
            props[i].isKinematic = true;
        }
    }

    void ReleaseProps()
    {
        for (int i = 0; i < props.Length; i++)
        {
            if (wasKinematic[i]) continue;            //leave originally-kinematic items alone
            props[i].isKinematic = false;
            props[i].Sleep();                      
        }
    }

    IEnumerator BrakeCoroutine()
    {
        yield return new WaitForSeconds(10);
        BeginBraking();
    }
}
