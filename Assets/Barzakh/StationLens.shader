Shader "Barzakh/Station Lens"
{
    Properties
    {
        _Fringe ("Color separation at edges (px)", Range(0, 3)) = 1.25
        _Falloff ("Lens falloff", Range(0, 0.5)) = 0.12
        _Grain ("Grain amplitude", Range(0, 0.025)) = 0.008
        _Toe ("Shadow lift", Range(0, 0.05)) = 0.022
        _Halation ("Highlight spread", Range(0, 0.3)) = 0.065
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Station lens"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Fringe, _Falloff, _Grain, _Toe, _Halation;
            CBUFFER_END

            float FineGrain(float2 pixel)
            {
                // A fixed cadence keeps the noise independent of the frame rate.
                float frame = floor(_Time.y * 18.0);
                float2 p = floor(pixel) + frac(frame * float2(.7548777, .5698403)) * 256.0;
                return frac(52.982 * frac(dot(p, float2(.06711056, .00583715)))) - .5;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 radius = uv * 2.0 - 1.0;
                float edge = saturate(dot(radius, radius) * .62);
                float2 offset = radius * edge * _Fringe * _BlitTexture_TexelSize.xy;
                half4 source = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                half3 outer = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + offset).rgb;
                half3 inner = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - offset).rgb;

                // Split light towards the periphery, keeping the interaction ray optically neutral.
                half3 col = half3(outer.r, source.g, inner.b);
                col = lerp(col, (outer + inner) * .5h, edge * .18h);
                col += max(max(outer, inner) - .42h, 0.h) * _Halation;
                col *= 1.h - _Falloff * edge * edge;

                // Shape the toe in perceptual space. Avoid banding on the long tiled walls.
                half3 signal = sqrt(max(col, 0.h));
                half y = dot(signal, half3(.2126h, .7152h, .0722h));
                half shade = saturate(1.h - 2.h * y);
                signal += shade * shade * _Toe * half3(.93h, .92h, 1.h);
                signal += FineGrain(input.positionCS.xy) * _Grain * saturate(1.1h - y);
                signal = max(signal, 0.h);
                return half4(signal * signal, source.a);
            }
            ENDHLSL
        }
    }
}
