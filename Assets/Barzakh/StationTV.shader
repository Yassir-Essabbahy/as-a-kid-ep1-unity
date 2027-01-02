Shader "Barzakh/Station TV"
{
    Properties
    {
        [NoScaleOffset] _EmissionMap ("Timetable mask", 2D) = "black" {}
        [HDR] _EmissionColor ("Phosphor", Color) = (1.46, 1.15, .72, 1)
        _Glass ("Smoked glass", Color) = (.054, .057, .064, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_EmissionMap);
        SAMPLER(sampler_EmissionMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _EmissionColor;
            half4 _Glass;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 uv1 : TEXCOORD1;
            float2 uv2 : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Interpolators
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            half facing : TEXCOORD1;
            float fog : TEXCOORD2;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        half3 Timetable(float2 uv)
        {
            // The original station artwork stores every dot in the green channel.
            half mask = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).g;
            // Cooler heading and warm times read separately behind the smoked glass.
            half3 color = lerp(_EmissionColor.rgb, _EmissionColor.rgb * half3(.78h,.86h,1.18h),
                               smoothstep(.763h, .80h, uv.y));
            return color * mask;
        }
        ENDHLSL

        Pass
        {
            Name "Display"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex TVVertex
            #pragma fragment TVFragment
            #pragma multi_compile_fog
            Interpolators TVVertex(Attributes v)
            {
                Interpolators o = (Interpolators)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.facing = saturate(dot(GetWorldSpaceNormalizeViewDir(ws), TransformObjectToWorldNormal(v.normalOS)));
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 TVFragment(Interpolators i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 d = i.uv * 2.0 - 1.0;
                half edge = saturate(dot(d, d) * .5);
                half grazing = 1.h - i.facing;
                half3 glass = _Glass.rgb * (.78h + .65h * i.uv.y + grazing * grazing);
                half3 phosphor = Timetable(i.uv) * ((1.h - .21h * edge) * (.7h + .3h * i.facing));
                return half4(MixFog(glass + phosphor, i.fog), 1.h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex BakeVertex
            #pragma fragment BakeFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            Interpolators BakeVertex(Attributes v)
            {
                Interpolators o = (Interpolators)0;
                o.positionCS = MetaVertexPosition(v.positionOS, v.uv1, v.uv2, unity_LightmapST, unity_DynamicLightmapST);
                o.uv = v.uv;
                return o;
            }
            half4 BakeFragment(Interpolators i) : SV_Target
            {
                MetaInput o = (MetaInput)0;
                o.Albedo = _Glass.rgb;
                o.Emission = Timetable(i.uv);
                return MetaFragment(o);
            }
            ENDHLSL
        }
    }
}
