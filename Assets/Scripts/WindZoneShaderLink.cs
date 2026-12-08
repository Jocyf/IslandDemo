using UnityEngine;

// Sends the settings of a directional WindZone to the Island tree shaders as global values.
// Add it to the GameObject that has the WindZone. Without it, each material uses its own wind values.
[ExecuteAlways]
[RequireComponent(typeof(WindZone))]
public class WindZoneShaderLink : MonoBehaviour
{
    private static readonly int DirectionId = Shader.PropertyToID("_IslandWindDirection");
    private static readonly int ParamsId = Shader.PropertyToID("_IslandWindParams");

    private WindZone windZone;

    private void OnEnable()
    {
        windZone = GetComponent<WindZone>();
        Apply();
    }

    private void Update()
    {
        Apply();
    }

    private void OnDisable()
    {
        // w = 0 makes the shaders fall back to the material values.
        Shader.SetGlobalVector(DirectionId, Vector4.zero);
    }

    private void Apply()
    {
        // Spherical wind zones are not supported by the tree shaders.
        bool directional = windZone.mode == WindZoneMode.Directional;
        Vector3 direction = transform.forward;

        Shader.SetGlobalVector(DirectionId, new Vector4(direction.x, direction.y, direction.z, directional ? 1f : 0f));
        Shader.SetGlobalVector(ParamsId, new Vector4(windZone.windMain, windZone.windTurbulence,
            windZone.windPulseMagnitude, windZone.windPulseFrequency));
    }
}
