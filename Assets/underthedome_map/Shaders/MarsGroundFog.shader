// BEYOND THE DOME | Przyziemna mgla dopasowana do terenu (URP Full Screen Pass)
// Gestosc liczona od wysokosci NAD GRUNTEM (mapa wysokosci terenu _FogHeightMap),
// wiec warstwa ma te sama grubosc w dolinach i na wzniesieniach.
// Uzywany przez Full Screen Pass Renderer Feature (Before Rendering Post Processing).
// Parametry ustawia skrypt Tools > Beyond the Dome > Setup Mars Atmosphere (material MARS_GroundFog).

Shader "Hidden/BeyondTheDome/MarsGroundFog"
{
    Properties
    {
        _FogHeightMap ("Terrain height map", 2D) = "black" {}
        _FogHeightRect ("Height map rect (minX, minZ, 1/sizeX, 1/sizeZ)", Vector) = (0, 0, 0.001, 0.001)
        _FogColor ("Fog colour", Color) = (0.72, 0.54, 0.40, 1)
        _FogDensity ("Density at ground (per metre)", Range(0, 2)) = 0.35
        _FogThickness ("Layer thickness (metres)", Range(0.1, 10)) = 1.0
        _FogMaxDistance ("Max distance (metres)", Float) = 280
        _FogSteps ("Ray steps", Range(4, 64)) = 24
        _FogNoiseScale ("Patch size (metres)", Float) = 25
        _FogNoiseStrength ("Patchiness", Range(0, 1)) = 0.5
        _FogSunStrength ("Sun glow in fog", Range(0, 5)) = 1.2
        _FogAnisotropy ("Sun glow focus", Range(0, 0.95)) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "MarsGroundFog"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_FogHeightMap); SAMPLER(sampler_FogHeightMap);
            float4 _FogHeightRect;
            float4 _FogColor;
            float  _FogDensity;
            float  _FogThickness;
            float  _FogMaxDistance;
            float  _FogSteps;
            float  _FogNoiseScale;
            float  _FogNoiseStrength;
            float  _FogSunStrength;
            float  _FogAnisotropy;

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

            float TerrainHeight(float2 xz)
            {
                float2 uv = saturate((xz - _FogHeightRect.xy) * _FogHeightRect.zw);
                return SAMPLE_TEXTURE2D_LOD(_FogHeightMap, sampler_FogHeightMap, uv, 0).r;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord.xy;
                half4 scene = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);

                #if UNITY_REVERSED_Z
                    float depth = SampleSceneDepth(uv);
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(uv));
                #endif
                float3 wp  = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 cam = _WorldSpaceCameraPos;
                float3 rd  = wp - cam;
                float dist = length(rd);
                rd /= max(dist, 1e-4);
                dist = min(dist, _FogMaxDistance);

                int   steps = (int)_FogSteps;
                float stepLen = dist / steps;
                float jitter = 0.5;    // bez losowego przesuniecia na piksel (to dawalo ziarno)
                float tau = 0;

                [loop]
                for (int i = 0; i < 64; i++)
                {
                    if (i >= steps) break;
                    float  t = (i + jitter) * stepLen;
                    float3 p = cam + rd * t;
                    float  above = max(p.y - TerrainHeight(p.xz), 0.0);
                    float  patch = 1.0 + (ValueNoise(p.xz / _FogNoiseScale) - 0.5) * 2.0 * _FogNoiseStrength;
                    tau += _FogDensity * exp(-above / _FogThickness) * patch * stepLen;
                }
                float fog = 1.0 - exp(-tau);

                // podswietlenie od slonca (funkcja fazowa Henyey-Greenstein)
                float g = _FogAnisotropy;
                float cosT = dot(rd, _MainLightPosition.xyz);
                float phase = (1.0 - g * g) / (4.0 * PI * pow(max(1.0 + g * g - 2.0 * g * cosT, 1e-3), 1.5));
                float3 col = _FogColor.rgb * (1.0 + _MainLightColor.rgb * phase * _FogSunStrength);

                scene.rgb = lerp(scene.rgb, col, saturate(fog));
                return scene;
            }
            ENDHLSL
        }
    }
}
