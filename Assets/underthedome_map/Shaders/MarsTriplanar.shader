// BEYOND THE DOME | Mars Triplanar (URP) v2
// Jeden shader dla terenu i skal, wszystko w przestrzeni swiata (metry), bez UV.
// Warstwy gruntu: piasek (red_sand) + plamy zwiru (red_laterite_soil_stones)
// Zbocza / skaly: rock_face triplanar, kolor dociagniety do gruntu.
// Maski z kolorow wierzcholkow terenu (Blender 02_maski_terenu):
//   R = zaglebienia, G = wysokosc 0..1, B = duze plamy, A = 1

Shader "Beyond The Dome/Mars Triplanar"
{
    Properties
    {
        [Header(Sand)]
        [NoScaleOffset] _SandAlbedo ("Sand Albedo (red_sand_diff)", 2D) = "white" {}
        [NoScaleOffset][Normal] _SandNormal ("Sand Normal (red_sand_nor_gl)", 2D) = "bump" {}
        _SandTiling ("Sand repeat every N metres", Float) = 3
        _SandMacroTiling ("Anti-tiling: 2nd layer every N metres", Float) = 23
        _SandMacroBlend ("Anti-tiling blend", Range(0, 1)) = 0.35
        _SandNormalStrength ("Sand normal strength", Range(0, 2)) = 1.2
        _SandContrast ("Sand contrast", Range(0.5, 3)) = 1.6
        _SandTint ("Sand tint", Color) = (1, 1, 1, 1)

        [Header(Gravel patches)]
        [NoScaleOffset] _GravelAlbedo ("Gravel Albedo (red_laterite_soil_stones_diff)", 2D) = "white" {}
        [NoScaleOffset][Normal] _GravelNormal ("Gravel Normal (red_laterite_soil_stones_nor_gl)", 2D) = "bump" {}
        _GravelTiling ("Gravel repeat every N metres", Float) = 2.5
        _GravelNormalStrength ("Gravel normal strength", Range(0, 2)) = 1.2
        _GravelAmount ("Gravel amount", Range(0, 1)) = 0.45
        _GravelPatchSize ("Gravel patch size (metres)", Float) = 18
        _GravelToSand ("Gravel brightness -> sand", Range(0, 1)) = 0.4

        [Header(Rock on steep slopes)]
        [NoScaleOffset] _RockAlbedo ("Rock Albedo (rock_face_diff)", 2D) = "white" {}
        [NoScaleOffset][Normal] _RockNormal ("Rock Normal (rock_face_nor_gl)", 2D) = "bump" {}
        _RockTiling ("Rock repeat every N metres", Float) = 6
        _RockNormalStrength ("Rock normal strength", Range(0, 2)) = 1
        _RockTint ("Rock tint", Color) = (1, 1, 1, 1)
        _RockToSand ("Rock colour -> ground colour", Range(0, 1)) = 0.35
        _SlopeStart ("Slope: rock starts (0 = flat, -1 = rock everywhere)", Range(-1, 1)) = 0.22
        _SlopeEnd ("Slope: full rock", Range(-1, 1)) = 0.55
        _SlopeNoise ("Slope edge breakup (noise)", Range(0, 0.5)) = 0.18
        _TriplanarSharpness ("Triplanar edge sharpness", Range(1, 16)) = 6

        [Header(Masks and variation)]
        [Toggle] _UseVertexMasks ("Use vertex colour masks (terrain only)", Float) = 1
        _LowColor ("Lowland tint (G = 0)", Color) = (0.82, 0.72, 0.66, 1)
        _HighColor ("Highland tint (G = 1)", Color) = (1, 0.97, 0.92, 1)
        _CavityColor ("Depression tint (R)", Color) = (0.55, 0.42, 0.37, 1)
        _CavityStrength ("Depression darkening", Range(0, 1)) = 0.2
        _MacroColor ("Large patch tint", Color) = (0.86, 0.72, 0.62, 1)
        _MacroStrength ("Large patch strength", Range(0, 1)) = 0.5
        _NoiseScale ("Large patch size (metres)", Float) = 45

        [Header(Surface)]
        _Smoothness ("Smoothness", Range(0, 1)) = 0.06
        _DetailAO ("Crevice darkening from textures", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _SandTiling;
            float _SandMacroTiling;
            half  _SandMacroBlend;
            half  _SandNormalStrength;
            half  _SandContrast;
            half4 _SandTint;
            float _GravelTiling;
            half  _GravelNormalStrength;
            half  _GravelAmount;
            float _GravelPatchSize;
            half  _GravelToSand;
            float _RockTiling;
            half  _RockNormalStrength;
            half4 _RockTint;
            half  _RockToSand;
            half  _SlopeStart;
            half  _SlopeEnd;
            half  _SlopeNoise;
            half  _TriplanarSharpness;
            half  _UseVertexMasks;
            half4 _LowColor;
            half4 _HighColor;
            half4 _CavityColor;
            half  _CavityStrength;
            half4 _MacroColor;
            half  _MacroStrength;
            float _NoiseScale;
            half  _Smoothness;
            half  _DetailAO;
        CBUFFER_END

        TEXTURE2D(_SandAlbedo);   SAMPLER(sampler_SandAlbedo);
        TEXTURE2D(_SandNormal);   SAMPLER(sampler_SandNormal);
        TEXTURE2D(_GravelAlbedo); SAMPLER(sampler_GravelAlbedo);
        TEXTURE2D(_GravelNormal); SAMPLER(sampler_GravelNormal);
        TEXTURE2D(_RockAlbedo);   SAMPLER(sampler_RockAlbedo);
        TEXTURE2D(_RockNormal);   SAMPLER(sampler_RockNormal);
        ENDHLSL

        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                half4  color      : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fogFactor  = ComputeFogFactor(o.positionCS.z);
                o.color      = input.color;
                return o;
            }

            // ---- szum wartosci (bez tekstury) do plam zwiru i duzych plam koloru
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float a = Hash21(i), b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            float Fbm(float2 p)
            {
                return ValueNoise(p) * 0.55 + ValueNoise(p * 2.13 + 17.1) * 0.3 + ValueNoise(p * 4.37 + 41.7) * 0.15;
            }

            // normalna z mapy rzutowanej z gory (whiteout blend, os Y)
            half3 TopNormal(half4 packed, half strength, half3 n, half axisSignY)
            {
                half3 t = UnpackNormalScale(packed, strength);
                t.x *= axisSignY;
                t = half3(t.xy + n.xz, abs(n.y) * t.z);
                t.z *= axisSignY;
                return normalize(t.xzy);
            }

            half Lum(half3 c) { return dot(c, half3(0.333h, 0.333h, 0.333h)); }

            half4 frag(Varyings input) : SV_Target
            {
                float3 pos = input.positionWS;
                half3  n   = normalize(input.normalWS);
                half3  axisSign = step(0.0h, n) * 2.0h - 1.0h;
                half4  m   = input.color;
                half   useMasks = _UseVertexMasks;

                // ---------- piasek: rzut z gory + warstwa anty-kafelkowa + kontrast
                float2 uvS = pos.xz / _SandTiling;
                uvS.x *= axisSign.y;
                half3 sandA = SAMPLE_TEXTURE2D(_SandAlbedo, sampler_SandAlbedo, uvS).rgb;
                float2 uvM = float2(pos.x * 0.8 - pos.z * 0.6, pos.x * 0.6 + pos.z * 0.8) / _SandMacroTiling;
                half3 sandM = SAMPLE_TEXTURE2D(_SandAlbedo, sampler_SandAlbedo, uvM).rgb;
                half3 sandCol = lerp(sandA, sandM, _SandMacroBlend);
                half  lumA = Lum(sandA);
                half  lumM = Lum(sandM);
                half  lumBlend = max(Lum(sandCol), 0.02h);
                sandCol *= max(0.0h, lumM + (lumA - lumM) * _SandContrast) / lumBlend;   // wiecej kontrastu ziarna
                sandCol = max(0.0h, Lum(sandCol) + (sandCol - Lum(sandCol)) * 1.15h);   // troche nasycenia
                sandCol *= _SandTint.rgb;
                half3 sandN = TopNormal(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, uvS), _SandNormalStrength, n, axisSign.y);

                // ---------- zwir: plamy z szumu (+ maska B), granica wg jasnosci kamykow
                float2 uvG = pos.xz / _GravelTiling;
                uvG.x *= axisSign.y;
                half3 gravA = SAMPLE_TEXTURE2D(_GravelAlbedo, sampler_GravelAlbedo, uvG).rgb;
                half  gravLum = Lum(gravA);
                half3 gravCol = lerp(gravA, gravA * (Lum(sandCol) / max(gravLum, 0.02h)), _GravelToSand);
                half3 gravN = TopNormal(SAMPLE_TEXTURE2D(_GravelNormal, sampler_GravelNormal, uvG), _GravelNormalStrength, n, axisSign.y);

                half patch = (half)Fbm(pos.xz / _GravelPatchSize);
                patch = lerp(patch, patch * 0.6h + m.b * 0.4h, useMasks);
                half slope = 1.0h - saturate(n.y);
                half gravelField = patch + slope * 0.8h + (gravLum - Lum(sandCol)) * 1.5h;   // wiecej zwiru przy podnozu
                half gravelW = smoothstep(1.0h - _GravelAmount, 1.0h - _GravelAmount + 0.12h, gravelField) * step(0.001h, _GravelAmount);

                half3 groundCol = lerp(sandCol, gravCol, gravelW);
                half3 groundN   = normalize(lerp(sandN, gravN, gravelW));

                // ---------- skala: triplanar
                half3 w = pow(abs(n), _TriplanarSharpness);
                w /= max(dot(w, 1.0h), 1e-4h);
                float2 uvX = pos.zy / _RockTiling;
                float2 uvY = pos.xz / _RockTiling;
                float2 uvZ = pos.xy / _RockTiling;
                uvX.x *= axisSign.x;
                uvY.x *= axisSign.y;
                uvZ.x *= -axisSign.z;
                half3 rockCol =
                    SAMPLE_TEXTURE2D(_RockAlbedo, sampler_RockAlbedo, uvX).rgb * w.x +
                    SAMPLE_TEXTURE2D(_RockAlbedo, sampler_RockAlbedo, uvY).rgb * w.y +
                    SAMPLE_TEXTURE2D(_RockAlbedo, sampler_RockAlbedo, uvZ).rgb * w.z;
                rockCol *= _RockTint.rgb;
                half3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, uvX), _RockNormalStrength);
                half3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, uvY), _RockNormalStrength);
                half3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, uvZ), _RockNormalStrength);
                tX.x *= axisSign.x;
                tY.x *= axisSign.y;
                tZ.x *= -axisSign.z;
                half3 an = abs(n);
                tX = half3(tX.xy + n.zy, an.x * tX.z);
                tY = half3(tY.xy + n.xz, an.y * tY.z);
                tZ = half3(tZ.xy + n.xy, an.z * tZ.z);
                tX.z *= axisSign.x;
                tY.z *= axisSign.y;
                tZ.z *= axisSign.z;
                half3 rockN = normalize(tX.zyx * w.x + tY.xzy * w.y + tZ.xyz * w.z);

                // ---------- grunt <-> skala wg nachylenia, z poszarpana granica
                half rockLum = Lum(rockCol);
                half groundLum = Lum(groundCol);
                half breakup = (patch - 0.5h) * 1.2h + (rockLum - groundLum) * 1.5h;
                half rockW = smoothstep(_SlopeStart, _SlopeEnd, slope + breakup * _SlopeNoise);
                rockCol = lerp(rockCol, groundCol * (rockLum / max(groundLum, 0.05h)), _RockToSand);

                half3 albedo   = lerp(groundCol, rockCol, rockW);
                half3 normalWS = normalize(lerp(groundN, rockN, rockW));

                // ---------- duze plamy koloru (szum; na terenie dodatkowo maska B)
                half big = (half)Fbm(pos.xz / _NoiseScale + 7.3);
                big = lerp(big, big * 0.5h + m.b * 0.5h, useMasks);
                albedo *= lerp(half3(1.0h, 1.0h, 1.0h), lerp(_MacroColor.rgb, half3(1.06h, 1.03h, 1.0h), big), _MacroStrength);

                // ---------- maski terenu
                half3 heightTint = lerp(_LowColor.rgb, _HighColor.rgb, m.g);
                half3 cavityTint = lerp(half3(1.0h, 1.0h, 1.0h), _CavityColor.rgb, m.r * _CavityStrength);
                albedo *= lerp(half3(1.0h, 1.0h, 1.0h), heightTint * cavityTint, useMasks);

                // ---------- przyciemnienie szczelin z jasnosci tekstur (tani AO)
                half detail = lerp(lerp(lumA, gravLum, gravelW), rockLum, rockW);
                half occlusion = saturate(lerp(1.0h, saturate(detail * 2.6h), _DetailAO));

                // ---------- oswietlenie URP
                InputData inputData = (InputData)0;
                inputData.positionWS = pos;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(pos);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    inputData.shadowCoord = ComputeScreenPos(TransformWorldToHClip(pos));
                #else
                    inputData.shadowCoord = TransformWorldToShadowCoord(pos);
                #endif
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = saturate(albedo);
                s.metallic = 0;
                s.specular = 0;
                s.smoothness = _Smoothness * (0.6h + 0.8h * detail);
                s.normalTS = half3(0, 0, 1);
                s.occlusion = occlusion;
                s.alpha = 1;

                half4 color = UniversalFragmentPBR(inputData, s);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1;
                return color;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; };

            V vertShadow(A input)
            {
                V o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                return o;
            }

            half4 fragShadow(V input) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };

            V vertDepth(A input)
            {
                V o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return o;
            }

            half4 fragDepth(V input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vertDN
            #pragma fragment fragDN
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            V vertDN(A input)
            {
                V o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 fragDN(V input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    float2 remapped = saturate(oct * 0.5 + 0.5);
                    return half4(PackFloat2To888(remapped), 0.0);
                #else
                    return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
