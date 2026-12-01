using UnityEngine;

public class StarField : MonoBehaviour
{
    [SerializeField] TrainMotion train;
    [SerializeField] GameObject starPrefab;
    [SerializeField] int count = 150;

    [Header("Volume around the train")]
    [SerializeField] float length = 160f;
    [SerializeField] Vector2 halfSize = new Vector2(40f, 20f);
    [SerializeField] Vector2 exclusion = new Vector2(4f, 3f);
    [SerializeField] Vector2 scaleRange = new Vector2(0.5f, 1.5f);

    [Header("Clearing")]
    [SerializeField] float clearDuration = 12f;   //time for the whole field to go; keep under TrainMotion.brakeDuration
    [SerializeField] float shrinkTime = 1.5f;     //how long each star takes to shrink away

    Transform[] stars;
    TrailRenderer[] trails;
    Vector3[] local;
    Vector3[] baseScale;
    float[] clearAt;
    bool[] gone;
    Quaternion rot;

    bool clearing;
    float clearTimer;

    void Start()
    {
        rot = Quaternion.LookRotation(train.ScrollDir, Vector3.up);
        stars = new Transform[count];
        trails = new TrailRenderer[count];
        local = new Vector3[count];
        baseScale = new Vector3[count];
        clearAt = new float[count];
        gone = new bool[count];

        Vector3 center = train.transform.position;
        for (int i = 0; i < count; i++)
        {
            Vector2 xy = RandomXY();
            local[i] = new Vector3(xy.x, xy.y, Random.Range(-length * 0.5f, length * 0.5f));

            var go = Instantiate(starPrefab, center + rot * local[i], Quaternion.identity, transform);
            go.transform.localScale *= Random.Range(scaleRange.x, scaleRange.y);

            stars[i] = go.transform;
            baseScale[i] = go.transform.localScale;
            trails[i] = go.GetComponentInChildren<TrailRenderer>();
            if (trails[i]) trails[i].Clear();
        }
    }

    //hook this to TrainMotion's On Brake Started event
    public void BeginClear()
    {
        if (clearing) return;
        clearing = true;
        clearTimer = 0f;

        float half = length * 0.5f;
        float latest = Mathf.Max(0f, clearDuration - shrinkTime);
        for (int i = 0; i < count; i++)
        {
            // upstream end (where the course arrives from) goes first, with some jitter
            float t01 = Mathf.InverseLerp(-half, half, local[i].z);
            t01 = Mathf.Clamp01(t01 + Random.Range(-0.15f, 0.15f));
            clearAt[i] = t01 * latest;
        }
    }

    void Update()
    {
        float step = train.CurrentSpeed * Time.deltaTime;
        Vector3 center = train.transform.position;
        float half = length * 0.5f;
        if (clearing) clearTimer += Time.deltaTime;
        int remaining = 0;

        for (int i = 0; i < count; i++)
        {
            if (gone[i]) continue;
            remaining++;

            local[i].z += step;
            bool wrapped = local[i].z > half;

            if (wrapped && clearing)
            {
                Remove(i);
                continue;
            }

            if (wrapped)
            {
                if (trails[i]) trails[i].emitting = false;
                Vector2 xy = RandomXY();
                local[i] = new Vector3(xy.x, xy.y, local[i].z - length);
            }

            stars[i].position = center + rot * local[i];

            if (wrapped && trails[i])
            {
                trails[i].Clear();
                trails[i].emitting = true;
            }

            if (clearing && clearTimer >= clearAt[i])
            {
                if (trails[i]) trails[i].emitting = false;   // let the existing streak fade
                float k = Mathf.Clamp01((clearTimer - clearAt[i]) / shrinkTime);
                stars[i].localScale = baseScale[i] * (1f - k);
                if (k >= 1f) Remove(i);
            }
        }

        if (clearing && remaining == 0) enabled = false;
    }

    void Remove(int i)
    {
        gone[i] = true;
        stars[i].localScale = Vector3.zero;
        float delay = 0f;
        if (trails[i])
        {
            trails[i].emitting = false;
            delay = trails[i].time;     // keep the object alive until its trail has faded
        }
        Destroy(stars[i].gameObject, delay);
    }

    Vector2 RandomXY()
    {
        for (int i = 0; i < 20; i++)
        {
            var v = new Vector2(Random.Range(-halfSize.x, halfSize.x),
                                Random.Range(-halfSize.y, halfSize.y));
            if (Mathf.Abs(v.x) > exclusion.x || Mathf.Abs(v.y) > exclusion.y) return v;
        }
        return new Vector2(halfSize.x, 0f);
    }
}