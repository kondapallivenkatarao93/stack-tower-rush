Shader "StackTowerRush/SkyGradient"
{
    Properties
    {
        _TopColor ("Top Zenith Color", Color) = (0.031, 0.220, 0.784, 1)
        _MidColor ("Mid Sky Color", Color) = (0.110, 0.482, 1.000, 1)
        _HorizonColor ("Horizon Glow Color", Color) = (0.788, 0.482, 1.000, 1)
        _BottomColor ("Lower Cloud Mist Color", Color) = (0.314, 0.176, 0.620, 1)
        _HorizonHeight ("Horizon Offset", Range(-0.5, 0.5)) = 0.04
        _HorizonSharpness ("Horizon Sharpness", Range(0.5, 8.0)) = 2.4
        _SunDirection ("Sun Direction", Vector) = (0.35, 0.42, 0.84, 0)
        _SunColor ("Sun Halo Color", Color) = (0.65, 0.90, 1.0, 1)
        _SunIntensity ("Sun Halo Intensity", Range(0, 2)) = 0.45
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half _HorizonHeight;
                half _HorizonSharpness;
                float4 _SunDirection;
                half4 _SunColor;
                half _SunIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirWS);
                float y = d.y - _HorizonHeight;

                // Continuous C1-smooth blend across upper sky, luminous horizon, and deep cloud-mist lower dome
                float upperT = smoothstep(-0.08, 0.55, y);
                float zenithT = smoothstep(0.08, 0.82, y);
                float lowerT = smoothstep(0.06, -0.62, y);

                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, upperT);
                sky = lerp(sky, _TopColor.rgb, zenithT);
                sky = lerp(sky, _BottomColor.rgb, lowerT);

                // Soft radiant pastel-cyan/pink atmospheric mist along the horizon band
                half horizonBand = exp(-abs(y) * _HorizonSharpness * 2.4);
                half3 horizonGlow = lerp(_HorizonColor.rgb, _SunColor.rgb, 0.38h);
                sky = lerp(sky, horizonGlow * 1.12h, horizonBand * 0.48h);

                // Broad upper sky sun glow / atmospheric scatter
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(d, sunDir));
                sky += _SunColor.rgb * (pow(sunDot, 6.0) * _SunIntensity);

                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
