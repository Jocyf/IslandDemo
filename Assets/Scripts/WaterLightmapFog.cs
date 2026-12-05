using UnityEngine;
using System.Collections;

[System.Serializable]
public partial class WaterLightmapFog : MonoBehaviour
{
    public float fogDensity;
    public Color fogColor;
    public Color baseColor;
    public float baseMultBlurPixels;
    public float blurOverDrive;
    public float depthAmbient;
    public Vector3 terrainSize;
    public Collider terrainCollider;
    public Texture2D texture;

    [UnityEngine.ContextMenu("Apply Fog")]
    public virtual void ApplyFog()
    {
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
                Vector3 vect = new Vector3( (float) (x / texture.width) * terrainSize.x, 400f, (float) (y / texture.height) * terrainSize.y);
                if (terrainCollider.Raycast(new Ray(vect, Vector3.up * -500), out hit, 500))
                {
                    float depth = 35.35f - hit.point.y;
                    if (x == 256)
                    {
                        MonoBehaviour.print(vect);
                    }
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
                Color temp = bColorTex.GetPixel((int) Mathf.Clamp(x, 0, texture.width - 1), (int) Mathf.Clamp(y, 0, texture.width - 1));
                curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                while (pix > 0)
                {
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x + pix, 0, texture.width - 1), (int) Mathf.Clamp(y, 0, texture.width - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x - pix, 0, texture.width - 1), (int) Mathf.Clamp(y, 0, texture.width - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x, 0, texture.width - 1), (int) Mathf.Clamp(y + pix, 0, texture.width - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    temp = bColorTex.GetPixel((int) Mathf.Clamp(x, 0, texture.width - 1), (int) Mathf.Clamp(y - pix, 0, texture.width - 1));
                    curCol = Color.Lerp(curCol, new Color(curCol.r * temp.r, curCol.g * temp.g, curCol.b * temp.b, curCol.a), lerp);
                    pix--;
                }
                texture.SetPixel((int) x, (int) y, curCol);
                y++;
            }
            x++;
        }
        texture.Apply();
        UnityEngine.Object.DestroyImmediate(bColorTex);
    }

    public WaterLightmapFog()
    {
        depthAmbient = 1.5f;
    }

}