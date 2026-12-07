Shader "Custom/DarknessOverlay"
{
    Properties
    {
        _DarknessColor ("Darkness Color", Color) = (0, 0, 0, 1)
        _DarknessStart ("Darkness Start", Float) = -10
        _DarknessEnd ("Darkness End", Float) = -40
        _DarknessFalloff ("Darkness Falloff", Range(0.1, 4)) = 0.5
        _MaxDarkness ("Maximum Darkness", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
        }

        Pass
        {
            Name "DarknessOverlay"

            Blend SrcAlpha OneMinusSrcAlpha

            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DarknessColor;
                float _DarknessStart;
                float _DarknessEnd;
                float _MaxDarkness;
                float _DarknessFalloff;
            CBUFFER_END

            #define MAX_LIGHTS 16

            int _LightCount;
            
            float4 _LightPositions[MAX_LIGHTS];
            float4 _LightDirections[MAX_LIGHTS];
            float4 _LightSettings[MAX_LIGHTS];

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);

                output.positionHCS = TransformWorldToHClip(output.positionWS);

                return output;
            }

            float CalculateVisibility(float2 worldPosition)
{
    float visibility = 0.0;

    for (int i = 0; i < _LightCount; i++)
    {
        float2 lightPosition = _LightPositions[i].xy;

        float radius = _LightPositions[i].z;
        float intensity = _LightPositions[i].w;

        float2 lightDirection = _LightDirections[i].xy;

        float coneCos = _LightDirections[i].z;
        float shape = _LightDirections[i].w;

        float softness = _LightSettings[i].x;

        float2 offset = worldPosition - lightPosition;

        float distanceToLight = length(offset);

        if (distanceToLight >= radius)
            continue;

        float radialVisibility = 1.0 - smoothstep(
            radius * (1.0 - softness),
            radius,
            distanceToLight
        );

        float angularVisibility = 1.0;

        if (shape > 0.5 && distanceToLight > 0.0001)
        {
            float2 directionToPixel = offset / distanceToLight;

            float alignment = dot(
                lightDirection,
                directionToPixel
            );

            float innerConeCos = lerp(
                coneCos,
                1.0,
                softness
            );

            angularVisibility = smoothstep(
                coneCos,
                innerConeCos,
                alignment
            );
        }

        float lightVisibility =
            radialVisibility *
            angularVisibility *
            intensity;

        visibility = max(visibility, lightVisibility);
    }

    return saturate(visibility);
}

half4 frag(Varyings input) : SV_Target
{
    float depthRange = max(
        _DarknessStart - _DarknessEnd,
        0.001
    );

    float darkness = saturate(
        (_DarknessStart - input.positionWS.y)
        / depthRange
    );

    darkness = pow(darkness, _DarknessFalloff);

    darkness *= _MaxDarkness;

    float visibility = CalculateVisibility(
        input.positionWS.xy
    );

    darkness *= 1.0 - visibility;

    return half4(
        _DarknessColor.rgb,
        darkness * _DarknessColor.a
    );
}

            ENDHLSL
        }
    }
}