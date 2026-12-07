Shader "Firefighter/Surface"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; half lighting : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert (Vertex v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Varyings, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.position = UnityObjectToClipPos(v.vertex);
                half3 n = UnityObjectToWorldNormal(v.normal);
                o.lighting = 0.83 + 0.19 * max(0, dot(n, normalize(half3(-0.25, 1, -0.8))));
                return o;
            }
            fixed4 frag (Varyings i) : SV_Target
            {
                return fixed4(_Color.rgb * i.lighting, 1.0);
            }
            ENDCG
        }
    }
}
