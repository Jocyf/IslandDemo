using UnityEngine;

public class WaterLightmapFog : MonoBehaviour
{
    public float fogDensity = 0.013f;
    public Color fogColor = new Color(0.257300347f, 0.8508065f, 0.802903235f, 0f);
    public Color baseColor = new Color(0.794354856f, 0.794354856f, 0.794354856f, 0f);
    public float baseMultBlurPixels = 4f;
    public float blurOverDrive = 0f;
    public float depthAmbient = 1.5f;
    public Vector3 terrainSize = new Vector3(2000f, 2000f, 2000f);
    public Collider terrainCollider;
    public Texture2D texture;


    [ContextMenu("Apply Fog")]
    public virtual void ApplyFog()
    {
        // validate references before processing
        if (texture == null || terrainCollider == null)
        {
            Debug.LogError("WaterLightmapFog: assign both the Texture and the Terrain Collider.", this);
            return;
        }
        if (!texture.isReadable)
        {
            Debug.LogError("WaterLightmapFog: the texture must have Read/Write enabled.", texture);
            return;
        }
        // offset the rays by the terrain world position
        Vector3 origin = terrainCollider.transform.position;
        RaycastHit hit = default(RaycastHit);
        float lerp = 0.0f;
        Texture2D bColorTex = new Texture2D(texture.width, texture.height);
        float x = 0f;
        float y = 0f;
        while (x < texture.width)
        {
            y = 0f;
            while (y < texture.height)
            {
                Vector3 vect = new Vector3(origin.x + (x / texture.width) * terrainSize.x, 400f, origin.z + (y / texture.height) * terrainSize.z);
                if (terrainCollider.Raycast(new Ray(vect, Vector3.up * -500), out hit, 500))
                {
                    float depth = 35.35f - hit.point.y;
                    if (depth > 0)
                    {
                        Color lightCol = texture.GetPixel((int) x, (int) y);
                        Color curCol = Color.Lerp(lightCol, Color.gray, (depthAmbient * depth) * fogDensity);
                        Vector3 fog = new Vector3(Mathf.Pow(fogColor.r, depth * fogDensity), Mathf.Pow(fogColor.g, depth * fogDensity), Mathf.Pow(fogColor.b, depth * fogDensity));
                        texture.SetPixel((int) x, (int) y, new Color((curCol.r * fog.x) * lightCol.a, (curCol.g * fog.y) * lightCol.a, (curCol.b * fog.z) * lightCol.a, curCol.a));
                        bColorTex.SetPixel((int) x, (int) y, new Color(baseColor.r, baseColor.g, baseColor.b, 1));
                    }
                    else
                    {
                        bColorTex.SetPixel((int) x, (int) y, Color.white);
                    }
                }
                y++;
            }
            x++;
        }
        //bColorTex.Apply();
        x = 0f;
        float pix = 0f;
        while (x < texture.width)
        {
            y = 0f;
            while (y < texture.height)
            {
                Color curCol = texture.GetPixel((int) x, (int) y);
                if (baseMultBlurPixels > 0)
                {
                    lerp = (1f / (4f * baseMultBlurPixels)) * (1 + blurOverDrive);
                    pix = baseMultBlurPixels;
                }
                else
                {
                    lerp = 1f;
                    pix = baseMultBlurPixels;
                }
                Color temp = bColorTex.GetPixel((int) Mathf.Clamp(x, 0, texture.width - 1), (int) Mathf.Clamp(y, 0, texture.height - 1));
                curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                while (pix > 0)
                {
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x + pix, 0, texture.width - 1), (int) Mathf.Clamp(y, 0, texture.height - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x - pix, 0, texture.width - 1), (int) Mathf.Clamp(y, 0, texture.height - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x, 0, texture.width - 1), (int) Mathf.Clamp(y + pix, 0, texture.height - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x, 0, texture.width - 1), (int) Mathf.Clamp(y - pix, 0, texture.height - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    pix--;
                }
                texture.SetPixel((int) x, (int) y, curCol);
                y++;
            }
            x++;
        }
        texture.Apply();
        DestroyImmediate(bColorTex);
    }
}