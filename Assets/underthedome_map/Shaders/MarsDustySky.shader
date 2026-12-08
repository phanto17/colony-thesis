// BEYOND THE DOME | Niebo Marsa w pyle (skybox URP)
// Horyzont ma kolor mgly, wiec teren gladko w nie przechodzi; slonce przeswituje
// przez pyl jako blada tarcza z szeroka poswiata. Kierunek slonca = Directional Light.

Shader "Beyond The Dome/Mars Dusty Sky"
{
    Properties
    {
        _HorizonColor ("Horizon colour (= fog colour)", Color) = (0.66, 0.48, 0.36, 1)
        _ZenithColor ("Zenith colour", Color) = (0.50, 0.36, 0.28, 1)
        _GradientPower ("Horizon -> zenith falloff", Range(0.1, 4)) = 0.8
        _SunColor ("Sun colour", Color) = (1.0, 0.88, 0.72, 1)
        _SunSize ("Sun disc size (degrees)", Range(0.2, 10)) = 1.6
        _SunDiskStrength ("Sun disc brightness", Range(0, 10)) = 2.2
        _SunGlowStrength ("Sun glow brightness", Range(0, 3)) = 0.55
        _SunGlowFocus ("Sun glow focus", Range(1, 200)) = 12
        _SunHaloStrength ("Wide halo brightness", Range(0, 2)) = 0.25
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HorizonColor;
                half4 _ZenithColor;
                half  _GradientPower;
                half4 _SunColor;
                half  _SunSize;
                half  _SunDiskStrength;
                half  _SunGlowStrength;
                half  _SunGlowFocus;
                half  _SunHaloStrength;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.dir = i.positionOS.xyz;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float  up = saturate(d.y);
                half3  col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, _GradientPower));

                float3 L = normalize(_MainLightPosition.xyz);
                float  c = saturate(dot(d, L));
                float  cosDisk = cos(radians(_SunSize * 0.5));
                float  disk = smoothstep(cosDisk - 0.00015, cosDisk + 0.00005, c);
                float  glow = pow(c, _SunGlowFocus);
                float  halo = pow(c, 3.0);
                // slonce chowa sie w pyle przy horyzoncie
                float  dust = smoothstep(-0.02, 0.15, L.y);
                col += _SunColor.rgb * (disk * _SunDiskStrength + glow * _SunGlowStrength + halo * _SunHaloStrength) * dust;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
