using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class WaveAnimation : MonoBehaviour
{
    public GameObject[] siblings;
    public int index;
    public float offset;
    public float slideMin;
    public float slideMax;
    public float slideSpeed;
    public float slideSharpness;
    public float scaleMin;
    public float scaleMax;
    public float scaleSpeed;
    public float scaleSharpness;
    public float fadeSpeed;
    public Vector3 baseScroll;
    public float baseRotation;
    public Vector3 baseScale;
    private Material theMaterial;
    private float slide;
    private float slideInertia;
    private float scale;
    private float scaleInertia;
    private Vector3 basePos;
    private Vector3 texScale;
    private float lastSlide;
    private float fade;
    private Color color;
    private Color fadeColor;
    public WaveAnimation original;
    public virtual void Start()
    {
        CheckHWSupport();
        object[] waves = new object[0];
        waves = GetComponents(typeof(WaveAnimation));
        if ((waves.Length == 1) && (original == null))
        {
            original = this;
        }
        foreach (GameObject s in siblings)
        {
            AddCopy(s, original, false);
        }
        if (waves.Length < GetComponent<Renderer>().materials.Length)
        {
            AddCopy(gameObject, original, true);
        }
        theMaterial = GetComponent<Renderer>().materials[index];
        color = theMaterial.GetColor("_Color");
        fadeColor = color;
        fadeColor.a = 0;
        texScale = theMaterial.GetTextureScale("_MainTex");
    }

    private void CheckHWSupport()
    {
        bool supported = GetComponent<Renderer>().sharedMaterial.shader.isSupported;
        foreach (GameObject s in siblings)
        {
            s.GetComponent<Renderer>().enabled = supported;
        }
        GetComponent<Renderer>().enabled = supported;
    }

    public virtual void Update()
    {
        CheckHWSupport();
        slideInertia = Mathf.Lerp(slideInertia, Mathf.PingPong((Time.time * scaleSpeed) + offset, 1), slideSharpness * Time.deltaTime);
        slide = Mathf.Lerp(slide, slideInertia, slideSharpness * Time.deltaTime);
        theMaterial.SetTextureOffset("_MainTex", new Vector3(index * 0.35f, Mathf.Lerp(slideMin, slideMax, slide) * 2, 0));
        theMaterial.SetTextureOffset("_Cutout", new Vector3(index * 0.79f, Mathf.Lerp(slideMin, slideMax, slide) / 2, 0));
        fade = Mathf.Lerp(fade, (slide - lastSlide) > 0 ? 0.3f : 0, Time.deltaTime * fadeSpeed);
        lastSlide = slide;
        theMaterial.SetColor("_Color", Color.Lerp(fadeColor, color, fade));
        scaleInertia = Mathf.Lerp(scaleInertia, Mathf.PingPong((Time.time * scaleSpeed) + offset, 1), scaleSharpness * Time.deltaTime);
        scale = Mathf.Lerp(scale, scaleInertia, scaleSharpness * Time.deltaTime);
        theMaterial.SetTextureScale("_MainTex", new Vector3(texScale.x, Mathf.Lerp(scaleMin, scaleMax, scale), texScale.z));
        basePos = basePos + (baseScroll * Time.deltaTime);
        Vector3 inverseScale = new Vector3(1 / baseScale.x, 1 / baseScale.y, 1 / baseScale.z);
        Matrix4x4 uvMat = Matrix4x4.TRS(basePos, Quaternion.Euler(baseRotation, 90, 90), inverseScale);
        theMaterial.SetMatrix("_WavesBaseMatrix", uvMat);
    }

    public virtual void AddCopy(GameObject ob, WaveAnimation original, bool copy)
    {
        WaveAnimation newWave = (WaveAnimation) ob.AddComponent(typeof(WaveAnimation));
        newWave.original = original;
        if (copy)
        {
            newWave.index = index + 1;
        }
        else
        {
            newWave.index = index;
        }
        newWave.offset = original.offset + (2f / (float) GetComponent<Renderer>().materials.Length);
        newWave.slideMin = original.slideMin;
        newWave.slideMax = original.slideMax;
        newWave.slideSpeed = original.slideSpeed + Random.Range(-original.slideSpeed / 5, original.slideSpeed / 5);
        newWave.slideSharpness = original.slideSharpness + Random.Range(-original.slideSharpness / 5, original.slideSharpness / 5);
        newWave.scaleMin = original.scaleMin;
        newWave.scaleMax = original.scaleMax;
        newWave.scaleSpeed = original.scaleSpeed + Random.Range(-original.scaleSpeed / 5, original.scaleSpeed / 5);
        newWave.scaleSharpness = original.scaleSharpness + Random.Range(-original.scaleSharpness / 5, original.scaleSharpness / 5);
        newWave.fadeSpeed = original.fadeSpeed;
        Vector3 randy = Random.onUnitSphere;
        randy.y = 0;
        newWave.baseScroll = randy.normalized * original.baseScroll.magnitude;
        newWave.baseRotation = Random.Range(0, 360);
        newWave.baseScale = original.baseScale * Random.Range(0.8f, 1.2f);
    }

    public WaveAnimation()
    {
        siblings = new GameObject[0];
        slideMin = -0.1f;
        slideMax = 0.4f;
        slideSpeed = 0.5f;
        slideSharpness = 1f;
        scaleMin = 1f;
        scaleMax = 0.4f;
        scaleSpeed = 0.5f;
        scaleSharpness = 0.5f;
        baseScroll = new Vector3(0.1f, 0, 0.3547f);
        baseScale = new Vector3(10f, 10, 10f);
        fade = 1f;
    }

}