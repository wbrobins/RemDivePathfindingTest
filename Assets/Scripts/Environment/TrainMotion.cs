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

    [Header("Braking visibility")]
    [SerializeField] bool hideRightSideOnBrake = true;

    [Header("Departure")]
    [SerializeField] float departDelay = 2f;       //time between the trigger and moving
    [SerializeField] float departDuration = 12f;
    [SerializeField] float departDistance = 300f;
    [SerializeField] AudioSource departSfx;

    [Header("Level")]
    [SerializeField] Rigidbody levelRb;        //kinematic Rigidbody on LevelRoot
    [SerializeField] float brakeDuration = 20f;

    [Header("Audio")]
    [SerializeField] AudioSource trainLoop;
    [SerializeField] AudioSource brakeSfx;

    public UnityEvent onBrakeStarted;
    public UnityEvent onStopped;               //enable enemies, doors, music, etc.
    public UnityEvent onDepartStarted;         //close doors, disable enemies, fade lighting back to night
    public UnityEvent onDeparted; 

    public float Speed01 { get; private set; } = 1f;
    public bool Stopped { get; private set; }
    public bool Departed { get; private set; }
    public Vector3 ScrollDir => dir;
    public float CurrentSpeed => cruiseSpeed * Speed01;

    Vector3 dir;
    Vector3 finalPos;      //LevelRoot's authored position
    float brakeT;
    bool braking;
    bool departRequested;
    bool departing;
    float departT;
    Rigidbody[] props;
    bool[] wasKinematic;
    float[] wraps;
    bool[] resetOnBrake;
    Vector3[] startPos;
    bool[] stayOnDepartAway;
    bool[] frozen;

    void Awake()
    {
        dir = scrollDirection.normalized;
        finalPos = levelRb.position;           //where the level is built
        FreezeProps();  
        levelRb.gameObject.SetActive(false);   //hidden until the event
        trails = new TrailRenderer[loopingScenery.Length];
        wraps = new float[loopingScenery.Length];
        resetOnBrake = new bool[loopingScenery.Length];
        startPos = new Vector3[loopingScenery.Length];
        stayOnDepartAway = new bool[loopingScenery.Length];
        frozen = new bool[loopingScenery.Length];

        for (int i = 0; i < loopingScenery.Length; i++)
        {
            trails[i] = loopingScenery[i].GetComponentInChildren<TrailRenderer>();
            var o = loopingScenery[i].GetComponent<WrapOverride>();
            wraps[i] = o ? o.wrapDistance : wrapDistance;
            resetOnBrake[i] = o && o.resetOnBrake;
            startPos[i] = loopingScenery[i].position;
            stayOnDepartAway[i] = o && o.stayOnDepartAway;
        }
    }

    void Start()
    {
        //StartCoroutine(BrakeCoroutine());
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
                ResetScenery();
                ReleaseProps();
                onStopped?.Invoke();
            }
        }

        if (departing && !Departed)
        {
            departT += Time.deltaTime;
            float u = Mathf.Clamp01(departT / departDuration);
            Speed01 = u;                               // linear ramp = constant acceleration

            if (u >= 1f)
            {
                Departed = true;
                Speed01 = 1f;
                levelRb.gameObject.SetActive(false);   // it's ~240 units away by now, so fog should hide this
                onDeparted?.Invoke();
            }
        }

        //scenery
        Vector3 step = dir * (cruiseSpeed * Speed01 * Time.deltaTime);
        for (int i = 0; i < loopingScenery.Length; i++)
        {
            if (frozen[i]) continue;
            
            Transform item = loopingScenery[i];
            item.position += step;

            float w = wraps[i];

            if (Vector3.Dot(item.position - transform.position, dir) > w)
            {
                var trail = trails[i];
                if (trail) trail.emitting = false;

                item.position -= dir * w * 2f;

                if (trail)
                {
                    trail.Clear();
                    trail.emitting = true;
                }
            }
        }

        if (trainLoop && !Stopped)
        {
            trainLoop.pitch = Mathf.Lerp(.6f, 1.1f, Speed01);
            trainLoop.volume = Mathf.Lerp(.01f, .05f, Speed01);
        }
    }

    void FixedUpdate()
    {
        if (departing && !Departed)
        {
            //distance traveled so far = (v * T / 2) * u^2, the mirror of the braking curve
            float u = Mathf.Clamp01(departT / departDuration);
            float traveled = cruiseSpeed * departDuration * 0.5f * u * u;
            levelRb.MovePosition(finalPos + dir * traveled);
            return;
        }

        if (!braking) return;

        float ub = Mathf.Clamp01(brakeT / brakeDuration);
        float remaining = cruiseSpeed * brakeDuration * 0.5f * (1f - ub) * (1f - ub);
        levelRb.MovePosition(finalPos - dir * remaining);
    }

    public void BeginBraking()
    {
        if (braking) return;
        braking = true;

        if (hideRightSideOnBrake) HideSceneryOnRight();

        float startOffset = cruiseSpeed * brakeDuration * 0.5f;
        levelRb.position = finalPos - dir * startOffset;
        levelRb.transform.position = levelRb.position;   //so it's correct on the frame it activates
        levelRb.gameObject.SetActive(true);

        if (brakeSfx) brakeSfx.Play();
        onBrakeStarted?.Invoke();
    }

    public void BeginDeparting()
    {
        if (departRequested || !Stopped) return;   //can only depart after arriving
        departRequested = true;
        onDepartStarted?.Invoke();
        StartCoroutine(DepartRoutine());
    }

    public void BeginDepartingAway()
    {
        PinScenery();
        onDepartStarted?.Invoke();
        StartCoroutine(DepartAwayRoutine());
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

    void HideSceneryOnRight()
    {
        for (int i = 0; i < loopingScenery.Length; i++)
        {
            var item = loopingScenery[i];
            if (!item) continue;

            //positive = right of the train, negative = left
            float side = Vector3.Dot(item.position - transform.position, transform.right);
            if (side <= 0f) continue;

            foreach (var r in item.GetComponentsInChildren<Renderer>(true))
                r.enabled = false;   //TrailRenderer is a Renderer too, so trails hide as well
        }
    }

    void ResetScenery()
    {
        for (int i = 0; i < loopingScenery.Length; i++)
        {
            if (!resetOnBrake[i]) continue;

            var trail = trails[i];
            if (trail) trail.emitting = false;

            loopingScenery[i].position = startPos[i];

            if (trail)
            {
                trail.Clear();
                trail.emitting = true;
            }
        }
    }

    void PinScenery()
    {
        for (int i = 0; i < loopingScenery.Length; i++)
        {
            if (!stayOnDepartAway[i]) continue;

            var item = loopingScenery[i];
            if (item.IsChildOf(transform))
                item.SetParent(null, true);   // true = keep world position

            frozen[i] = true;
        }
    }

    IEnumerator BrakeCoroutine()
    {
        yield return new WaitForSeconds(10);
        BeginBraking();
    }

    IEnumerator DepartRoutine()
    {
        yield return new WaitForSeconds(departDelay);

        braking = false;     //otherwise the braking block in Update would re-trigger
        Stopped = false;     //lets the engine audio update again
        departT = 0f;

        FreezeProps();       //loose items would otherwise be left behind as the level slides away

        if (trainLoop) trainLoop.Play();
        if (departSfx) departSfx.Play();
        departing = true;
    }

    IEnumerator DepartAwayRoutine()
    {
        yield return new WaitForSeconds(departDelay);

        Vector3 start = transform.position;
        Vector3 travelDir = -dir;
        float t = 0f;
        while(t < departDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / departDuration);

            transform.position = start + travelDir * (departDistance * u * u);

            if (trainLoop)
            {
                trainLoop.pitch = Mathf.Lerp(.6f, 1.1f, u);
                trainLoop.volume = Mathf.Lerp(.01f, .05f, u);
            }
            yield return null;
        }

        onDeparted?.Invoke();
        gameObject.SetActive(false);
    }
}
