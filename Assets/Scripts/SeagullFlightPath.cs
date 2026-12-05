using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class SeagullFlightPath : MonoBehaviour
{
    public float flySpeed;
    public float highFlyHeight;
    public float normalFlyHeight;
    public float lowFlyHeight;
    public float flyDownSpeed;
    public float circleRadius;
    public float circleSpeed;
    public float circleTime;
    public float awayTime;
    public Vector3 offset;

    private Transform myT;
    private Transform player;
    private Vector3 awayDir;
    private float flyHeight;
    private Collider col;
    private RaycastHit hit;
    private float distToTarget;
    private float lastHeight;
    private float height;
    private Vector3 terrainSize;
    private TerrainData terrainData;
    private float dTime;


    public virtual void Start()
    {
        terrainData = Terrain.activeTerrain.terrainData;
        terrainSize = terrainData.size;
        col = Terrain.activeTerrain.GetComponent<Collider>();
        myT = transform;
        player = GameObject.FindWithTag("Player").transform;
        StartCoroutine(MainRoutine());
    }

    public virtual IEnumerator MainRoutine()
    {
        while (true)
        {
            yield return StartCoroutine(ReturnToPlayer());
            yield return StartCoroutine(CirclePlayer());
            yield return StartCoroutine(FlyAway());
        }
    }

    public virtual IEnumerator ReturnToPlayer()
    {
        distToTarget = 100f;
        while (distToTarget > 10)
        {
            Vector3 toPlayer = player.position - myT.position;
            toPlayer.y = 0;
            distToTarget = toPlayer.magnitude;
            Vector3 targetPos = Vector3.zero;
            if (distToTarget > 0)
            {
                targetPos = transform.position + ((toPlayer / distToTarget) * 10);
            }
            else
            {
                targetPos = Vector3.zero;
            }
            targetPos.y = terrainData.GetInterpolatedHeight(targetPos.x / terrainSize.x, targetPos.z / terrainSize.z);
            Vector3 normal = terrainData.GetInterpolatedNormal(targetPos.x / terrainSize.x, targetPos.z / terrainSize.z);
            offset = new Vector3(normal.x * 40, 0, normal.z * 40);
            flyHeight = distToTarget > 80 ? highFlyHeight : lowFlyHeight;
            if (distToTarget > 0)
            {
                Move(targetPos - transform.position);
            }
            yield return new WaitForSeconds(dTime);
        }
    }

    public virtual IEnumerator CirclePlayer()
    {
        float time = 0f;
        while (time < circleTime)
        {
            Vector3 circlingPos = player.position + new Vector3(Mathf.Cos(Time.time * circleSpeed) * circleRadius, 0, Mathf.Sin(Time.time * circleSpeed) * circleRadius);
            circlingPos.y = terrainData.GetInterpolatedHeight(circlingPos.x / terrainSize.x, circlingPos.z / terrainSize.z);
            Vector3 normal = terrainData.GetInterpolatedNormal(circlingPos.x / terrainSize.x, circlingPos.z / terrainSize.z);
            offset = new Vector3(normal.x * 40, 0, normal.z * 40);
            flyHeight = normalFlyHeight;
            Move(circlingPos - myT.position);
            time = time + dTime;
            yield return new WaitForSeconds(dTime);
        }
    }

    public virtual IEnumerator FlyAway()
    {
        float radians = (Random.value * 2) * Mathf.PI;
        awayDir = new Vector3(Mathf.Cos(radians), 0, Mathf.Sin(radians));
        float time = 0f;
        while (time < awayTime)
        {
            Vector3 away = player.position + (awayDir * 1000);
            away.y = 0;
            Vector3 toAway = away - transform.position;
            distToTarget = toAway.magnitude;
            Vector3 targetPos = Vector3.zero;
            if (distToTarget > 0)
            {
                targetPos = transform.position + ((toAway / distToTarget) * 10);
            }
            else
            {
                targetPos = Vector3.zero;
            }
            targetPos.y = terrainData.GetInterpolatedHeight(targetPos.x / terrainSize.x, targetPos.z / terrainSize.z);
            Vector3 normal = terrainData.GetInterpolatedNormal(targetPos.x / terrainSize.x, targetPos.z / terrainSize.z);
            offset = new Vector3(normal.x * 40, 0, normal.z * 40);
            flyHeight = highFlyHeight;
            Move(targetPos - transform.position);
            time = time + dTime;
            yield return new WaitForSeconds(dTime);
        }
    }

    public virtual void Move(Vector3 delta)
    {
        delta.y = 0;
        delta = (delta.normalized * flySpeed) * dTime;
        Vector3 newPos = new Vector3(myT.position.x + delta.x, 1000, myT.position.z + delta.z);
        float newHeight = 0f;
        if (col.Raycast(new Ray(newPos, -Vector3.up), out hit, 2000))
        {
            newHeight = hit.point.y;
        }
        else
        {
            newHeight = 0f;
        }
        if (newHeight < lastHeight)
        {
            height = Mathf.Lerp(height, newHeight, flyDownSpeed * dTime);
        }
        else
        {
            height = newHeight;
        }
        lastHeight = newHeight;
        myT.position = new Vector3(newPos.x, Mathf.Clamp(height, 35.28f, 1000f) + flyHeight, newPos.z);
    }

    public SeagullFlightPath()
    {
        flySpeed = 15f;
        highFlyHeight = 80f;
        normalFlyHeight = 40f;
        lowFlyHeight = 20f;
        flyDownSpeed = 0.1f;
        circleRadius = 60f;
        circleSpeed = 0.2f;
        circleTime = 15f;
        awayTime = 20f;
        dTime = 0.1f;
    }

}