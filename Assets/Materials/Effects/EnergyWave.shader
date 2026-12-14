
Shader "Nucleus/EnergyWave"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Float) = 3
        _Radius ("Ring Radius", Range(0,0.5)) = 0.42
        _Thickness ("Thickness", Range(0.001,0.1)) = 0.012
        _Softness ("Softness", Range(0.001,0.1)) = 0.025
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Intensity;
                float _Radius;
                float _Thickness;
                float _Softness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                OUT.positionHCS =
                    TransformObjectToHClip(IN.positionOS.xyz);

                OUT.uv = IN.uv;
                OUT.color = IN.color;

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centeredUV = IN.uv - 0.5;

                float distanceFromCenter =
                    length(centeredUV);

                float ringDistance =
                    abs(distanceFromCenter - _Radius);

                float ring = 1.0 - smoothstep(
                    _Thickness,
                    _Thickness + _Softness,
                    ringDistance
                );

                float3 color =
                    IN.color.rgb *
                    _Tint.rgb *
                    _Intensity;

                float alpha =
                    ring * IN.color.a * _Tint.a;

                return half4(color, alpha);
            }

            ENDHLSL
        }
    }
}
