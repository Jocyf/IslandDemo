// Editor-only shader used by TreeBillboardGenerator to photograph a tree.
// Outputs albedo with the self-occlusion of the Island tree shaders baked in, stored at half
// intensity (Island/Tree Billboard (URP) multiplies it back by 2).
Shader "Hidden/Island/Tree Billboard Capture"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _Color;
            float _Cutoff;
            float _BaseLight;
            float _AO;
            float _Brightness;

            struct Attributes
            {
                float4 vertex : POSITION;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float occlusion : TEXCOORD1;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.occlusion = max(0.0, v.tangent.w * _AO) + _BaseLight;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float4 albedo = tex2D(_MainTex, i.uv);
                clip(albedo.a - _Cutoff);
                float3 color = albedo.rgb * _Color.rgb * _Brightness * i.occlusion * 0.5;
                return float4(saturate(color), 1.0);
            }
            ENDCG
        }
    }
}
