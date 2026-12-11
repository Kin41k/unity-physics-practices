// Полупрозрачная окраска перекладин: цвет и альфа берутся из материала, учитывается туман сцены.
Shader "Practice 2/Gate glass"
{
    Properties { _BaseColor ("Tint", Color) = (0.1, 0.9, 0.85, 0.65) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Tint"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; half fog : TEXCOORD0; };
            // Вершинная функция переводит вершину в координаты экрана и вычисляет степень тумана.
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            // Пиксельная функция смешивает цвет с туманом и возвращает заданную прозрачность.
            half4 Frag(Varyings input) : SV_Target
            { return half4(MixFog(_BaseColor.rgb, input.fog), _BaseColor.a); }
            ENDHLSL
        }
    }
}
