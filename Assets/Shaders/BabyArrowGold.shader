Shader "DSL/Baby Arrow Gold"
{
    Properties { _Color ("Gold", Color) = (1, 0.78, 0.15, 1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }
        Pass
        {
            ZWrite Off
            ZTest Always
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            fixed4 _Color;
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                o.normal = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normal);
                // View-space studio lighting keeps the cue readable in the dark baby room.
                float3 light = normalize(float3(-0.45, 0.65, 0.8));
                float diffuse = saturate(dot(n, light));
                float specular = pow(saturate(dot(n, normalize(light + float3(0, 0, 1)))), 40);
                float rim = pow(1 - saturate(n.z), 3);
                return fixed4(_Color.rgb * (0.38 + 0.62 * diffuse) + float3(1, 0.92, 0.7) * specular * 0.65 + _Color.rgb * rim * 0.12, 1);
            }
            ENDCG
        }
    }
}
