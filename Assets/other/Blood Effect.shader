Shader "Universal Render Pipeline/Particles/Blood Effect"
{
    Properties
    {
        [Header (Color Controls)]
        [HDR] _BaseColor ("Base Color Mult", Color) = (1,1,1,1)
        _LightStr ("Lighting Strength", float) = 0.85
        _AlphaMin ("Alpha Clip Min", Range (-0.01, 1.01)) = 0.1
        _AlphaSoft ("Alpha Clip Softness", Range (0,1)) = 0.022
        _EdgeDarken ("Edge Darkening", float) = 1.0
        _ProcMask ("Procedural Mask Strength", float) = 1.0

        [Header (Mask Controls)]
        _MainTex ("Mask Texture", 2D) = "white" {}
        _MaskStr ("Mask Strength", float) = 0.7
        _Columns ("Flipbook Columns", Int) = 1
        _Rows ("Flipbook Rows", Int) = 1
        _ChannelMask ("Channel Mask", Vector) = (1,0,0,0)
        [Toggle] _FlipU("Flip U Randomly", float) = 0
        [Toggle] _FlipV("Flip V Randomly", float) = 0

        [Header (Noise Controls)]
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        _NoiseAlphaStr ("Noise Strength", float) = 0.8
        _ChannelMask2 ("Channel Mask",Vector) = (1,0,0,0)
        _Randomize ("Randomize Noise", float) = 1.0

        [Header (Vertex Physics)]
        _FallOffset ("Gravity Offset", range(-1,0)) = -1.0
        _FallRandomness ("Gravity Randomness", float) = 0.25
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "RenderPipeline"="UniversalPipeline"
            "IgnoreProjector"="True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float4 texcoord0 : TEXCOORD0; 
                float3 texcoord1 : TEXCOORD1; 
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
                float3 customData : TEXCOORD1;
                float fogCoord : TEXCOORD2;
            };

            sampler2D _MainTex;
            sampler2D _NoiseTex;

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _NoiseTex_ST;
                half4 _BaseColor;
                half _AlphaMin;
                half _AlphaSoft;
                half _ProcMask;
                half _MaskStr;
                half _Columns;
                half _Rows;
                half4 _ChannelMask;
                half _FlipU;
                half _FlipV;
                half _NoiseAlphaStr;
                half4 _ChannelMask2;
                half _Randomize;
                half _FallOffset;
                half _FallRandomness;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o = (Varyings)0;

                // Базовая симуляция физики из старого шейдера
                float lifetime = v.texcoord0.w;
                lifetime = lifetime * lifetime + (_FallOffset + ((v.texcoord0.z - 0.5) * _FallRandomness)) * lifetime;
                float3 fallPos = lifetime * float3(0, v.texcoord1.z, 0);

                // Трансформации матриц под URP
                float3 worldPos = TransformObjectToWorld(v.positionOS.xyz) + fallPos;
                o.positionCS = TransformWorldToHClip(worldPos);

                float2 UVflip = round(frac(float2(v.texcoord0.z * 13, v.texcoord0.z * 8)));
                UVflip = UVflip * 2 - 1;
                UVflip = lerp(1, UVflip, float2(_FlipU, _FlipV));

                o.uv.xy = TRANSFORM_TEX(v.texcoord0.xy * UVflip, _MainTex);
                o.uv.zw = o.uv.xy * half2(_Columns, _Rows) + v.texcoord0.z * half2(3,8) * _Randomize;

                o.color = v.color;
                o.color.a = o.color.a * o.color.a + _AlphaMin;
                o.customData = float3(v.texcoord1.xy, v.texcoord0.z);
                o.fogCoord = ComputeFogFactor(o.positionCS.z);

                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                // Семплинг маски
                half4 mask = tex2D(_MainTex, i.uv.xy);
                mask = saturate(lerp(1, mask, _MaskStr));

                half2 tempUV = frac(i.uv.xy * half2(_Columns, _Rows)) - 0.5;
                tempUV *= tempUV * 4;
                half edgeMask = saturate(tempUV.x + tempUV.y);
                edgeMask = 1 - (edgeMask * edgeMask);
                edgeMask = lerp(1.0, edgeMask, _ProcMask);

                mask *= edgeMask;
                half4 col = max(0.001, i.color);
                col.a = saturate(dot(mask, _ChannelMask));

                // Шум
                half4 noise4 = tex2D(_NoiseTex, i.uv.zw * _NoiseTex_ST.xy + _NoiseTex_ST.zw * i.customData.x);
                half noise = dot(noise4, _ChannelMask2);
                noise = saturate(lerp(1, noise, _NoiseAlphaStr));

                // Alpha Clip
                col.a *= noise;
                half preClipAlpha = col.a;
                half clippedAlpha = saturate((preClipAlpha * i.color.a - _AlphaMin) / max(0.001, _AlphaSoft));
                col.a = clippedAlpha;

                col.rgb *= _BaseColor.rgb;
                col.rgb = MixFog(col.rgb, i.fogCoord);
                
                return col;
            }
            ENDHLSL
        }
    }
}