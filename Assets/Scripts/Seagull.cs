using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class Seagull : MonoBehaviour
{
    public AudioClip[] sounds;
    public float soundFrequency;
    public float minSpeed;
    public float turnSpeed;
    public float randomFreq;
    public float randomForce;
    public float toOriginForce;
    public float toOriginRange;
    public float damping;
    public float gravity;
    public float avoidanceRadius;
    public float avoidanceForce;
    public float followVelocity;
    public float followRadius;
    public float bankTurn;
    public bool raycast;
    public float bounce;

    private SeagullFlightPath target;
    private Transform origin;
    private Vector3 velocity;
    private Vector3 normalizedVelocity;
    private Vector3 randomPush;
    private Vector3 originPush;
    private Vector3 gravPush;
    private RaycastHit hit;
    private Transform[] objects;
    private Seagull[] otherSeagulls;
    private Animation animationComponent;
    private Transform transformComponent;
    private bool gliding;
    private float bank;
    private AnimationState glide;

    public virtual void Start()
    {
        randomFreq = 1f / randomFreq;
        gameObject.tag = transform.parent.gameObject.tag;
        animationComponent = (Animation) GetComponentInChildren(typeof(Animation));
        animationComponent.Blend("fly");
        animationComponent["fly"].normalizedTime = Random.value;
        glide = animationComponent["glide"];
        origin = transform.parent;
        target = (SeagullFlightPath) origin.GetComponent(typeof(SeagullFlightPath));
        transform.parent = transform.parent.parent; // null; /**/
        transformComponent = transform;
        Component[] tempSeagulls = new Component[0];
        if (transform.parent)
        {
            tempSeagulls = transform.parent.GetComponentsInChildren(typeof(Seagull));
        }
        objects = new Transform[tempSeagulls.Length];
        otherSeagulls = new Seagull[tempSeagulls.Length];
        int i = 0;
        while (i < tempSeagulls.Length)
        {
            objects[i] = tempSeagulls[i].transform;
            otherSeagulls[i] = (Seagull) tempSeagulls[i];
            i++;
        }
        StartCoroutine(UpdateRandom());
    }

    public virtual IEnumerator UpdateRandom()
    {
        while (true)
        {
            randomPush = Random.insideUnitSphere * randomForce;
            yield return new WaitForSeconds(randomFreq + Random.Range(-randomFreq / 2, randomFreq / 2));
        }
    }

    public virtual void Update()
    {
        float speed = velocity.magnitude;
        Vector3 avoidPush = Vector3.zero;
        Vector3 avgPoint = Vector3.zero;
        int count = 0;
        float f = 0f;
        Vector3 myPosition = transformComponent.position;
        int i = 0;
        Vector3 forceV = Vector3.zero;
        float d = 0f;
        while (i < objects.Length)
        {
            Transform o = objects[i];
            if (o != transformComponent)
            {
                Vector3 otherPosition = o.position;
                avgPoint = avgPoint + otherPosition;
                count++;
                forceV = myPosition - otherPosition;
                d = forceV.magnitude;
                if (d < followRadius)
                {
                    if (d < avoidanceRadius)
                    {
                        f = 1f - (d / avoidanceRadius);
                        if (d > 0)
                        {
                            avoidPush = avoidPush + (((forceV / d) * f) * avoidanceForce);
                        }
                    }
                    f = d / followRadius;
                    Seagull otherSealgull = otherSeagulls[i];
                    avoidPush = avoidPush + ((otherSealgull.normalizedVelocity * f) * followVelocity);
                }
            }
            i++;
        }

        Vector3 toAvg = Vector3.zero;
        if (count > 0)
        {
            avoidPush = avoidPush / count;
            toAvg = (avgPoint / count) - myPosition;
        }
        else
        {
            toAvg = Vector3.zero;
        }
        forceV = (origin.position + target.offset) - myPosition;
        d = forceV.magnitude;
        f = d / toOriginRange;
        if (d > 0)
        {
            originPush = ((forceV / d) * f) * toOriginForce;
        }
        if ((speed < minSpeed) && (speed > 0))
        {
            velocity = (velocity / speed) * minSpeed;
        }
        
        Vector3 wantedVel = velocity;
        wantedVel = wantedVel - ((wantedVel * damping) * Time.deltaTime);
        wantedVel = wantedVel + (randomPush * Time.deltaTime);
        wantedVel = wantedVel + (originPush * Time.deltaTime);
        wantedVel = wantedVel + (avoidPush * Time.deltaTime);
        wantedVel = wantedVel + ((toAvg.normalized * gravity) * Time.deltaTime);
        Vector3 diff = transformComponent.InverseTransformDirection(wantedVel - velocity).normalized;
        bank = Mathf.Lerp(bank, diff.x, Time.deltaTime * 0.8f);
        velocity = Vector3.RotateTowards(velocity, wantedVel, turnSpeed * Time.deltaTime, 100f);
        transformComponent.rotation = Quaternion.LookRotation(velocity);
        transformComponent.Rotate(0, 0, -bank * bankTurn);
        // Raycast
        float distance = speed * Time.deltaTime;
        if ((raycast && (distance > 0f)) && Physics.Raycast(myPosition, velocity, out hit, distance))
        {
            velocity = Vector3.Reflect(velocity, hit.normal) * bounce;
        }
        else
        {
            transformComponent.Translate(velocity * Time.deltaTime, Space.World);
        }
        // Animation Controls
        if (speed > 0)
        {
            float up = (velocity / speed).y;
            if (gliding && (up > 0))
            {
                gliding = false;
                animationComponent.Blend("glide", 0f, 0.2f);
                animationComponent.Blend("fly", 1f, 0.2f);
            }
            if (!gliding && (up < -0.2f))
            {
                gliding = true;
                animationComponent.Blend("glide", 1f, 0.2f);
                animationComponent.Blend("fly", 0f, 0.2f);
                glide.speed = 0;
            }
        }
        // Sounds
        if (SeagullSoundHeat.heat < Mathf.Pow(Random.value, (1 / soundFrequency) / Time.deltaTime))
        {
            AudioSource.PlayClipAtPoint(sounds[Random.Range(0, sounds.Length)], myPosition, 0.9f);
            SeagullSoundHeat.heat = SeagullSoundHeat.heat + ((1 / soundFrequency) / 10);
        }
        normalizedVelocity = velocity.normalized;
    }

    public Seagull()
    {
        sounds = new AudioClip[0];
        soundFrequency = 1f;
        bounce = 0.8f;
    }

}