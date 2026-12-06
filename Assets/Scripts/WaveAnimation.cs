using UnityEngine;

public class WaveAnimation : MonoBehaviour
{
    public GameObject[] siblings = new GameObject[0];
    public int index;
    public float offset;
    public float slideMin = -0.3f;
    public float slideMax = 0.4f;
    public float slideSpeed = 0.3f;
    public float slideSharpness = 1.2f;
    public float scaleMin = 6f;
    public float scaleMax = 3f;
    public float scaleSpeed = 0.3f;
    public float scaleSharpness = 0.75f;
    public float fadeSpeed;
    public Vector3 baseScroll = new Vector3(-0.25f, 0, 0.05f);
    public float baseRotation = 125f;
    public Vector3 baseScale = new Vector3(10f, 10f, 10f);

    private Material theMaterial;
    private float slide;
    private float slideInertia;
    private float scale;
    private float scaleInertia;
    private Vector3 basePos;
    private Vector3 texScale;
    private float lastSlide;
    private float fade = 1f;
    private Color color;
    private Color fadeColor;
    public WaveAnimation original;

    private Renderer _renderer;

    public virtual void Start()
    {
        _renderer = GetComponent<Renderer>();
        if(_renderer == null)
        {
            Debug.LogError("WaveAnimation needs a Renderer on " + name, this);
            enabled = false;
            return;
        }

        CheckHWSupport();

        WaveAnimation[] waves = GetComponents<WaveAnimation>();
        if ((waves.Length == 1) && (original == null))
        {
            original = this;
        }
        foreach (GameObject s in siblings)
        {
            AddCopy(s, original, false);
        }
        if (waves.Length < _renderer.materials.Length)
        {
            AddCopy(gameObject, original, true);
        }
        theMaterial = _renderer.materials[index];
        color = theMaterial.GetColor("_Color");
        fadeColor = color;
        fadeColor.a = 0;
        texScale = theMaterial.GetTextureScale("_MainTex");
    }

    private void CheckHWSupport()
    {
        bool supported = _renderer.sharedMaterial.shader.isSupported;
        foreach (GameObject s in siblings)
        {
            s.GetComponent<Renderer>().enabled = supported;
        }
        _renderer.enabled = supported;
    }

    public virtual void Update()
    {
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
        newWave.offset = original.offset + (2f / (float) _renderer.materials.Length);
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

}