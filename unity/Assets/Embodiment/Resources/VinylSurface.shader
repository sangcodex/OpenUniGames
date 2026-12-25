Shader "OpenCampus/VinylSurface"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 1.5)) = 0.60
        _HasNormalMap ("Has Normal Map", Float) = 0
        _NormalIsRgb ("GLTF RGB Normal Map", Float) = 0
        _Roughness ("Roughness", Range(0.05, 1)) = 0.36
        _Subsurface ("Warm Wrap", Range(0, 1)) = 0.42
        _SubsurfaceColor ("Subsurface Tint", Color) = (1, 0.78, 0.54, 1)
        _RimStrength ("Rim", Range(0, 1)) = 0.30
        _Glow ("Self Glow", Range(0, 1)) = 0
        _UseVertexColor ("Use Vertex Color", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Back

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"

        sampler2D _MainTex;
        float4 _MainTex_ST;
        sampler2D _BumpMap;
        float4 _BumpMap_ST;

        half4 _Color;
        half _BumpScale;
        half _HasNormalMap;
        half _NormalIsRgb;
        half _Roughness;
        half _Subsurface;
        half4 _SubsurfaceColor;
        half _RimStrength;
        half _Glow;
        half _UseVertexColor;

        half _Sunset;
        half _Evening;
        float4 _ReadingRoom;
        float4 _WalkMist;
        float4 _WalkerLampEye;
        float4 _WalkerFrustum;

        half3 UnpackWorldNormalSafe(float2 uvBump, half3 worldNormal, half3 worldTangent, half3 worldBitangent)
        {
            half3 n = normalize(worldNormal);
            if (_HasNormalMap < 0.5)
            {
                return n;
            }
            half bitangentLenSq = dot(worldBitangent, worldBitangent);
            if (bitangentLenSq < 1e-5)
            {
                return n;
            }
            // Runtime glTFast decodes normal maps as raw standard RGB (R=X, G=Y, B=Z, A=1),
            // whereas Unity DXT5nm expects (A=X, G=Y). Decode according to _NormalIsRgb so
            // soft-vinyl meshes never bend normals sideways across UV island boundaries.
            half4 packedNormal = tex2D(_BumpMap, uvBump);
            half3 tangentSample;
            if (_NormalIsRgb > 0.5)
            {
                half2 xy = (packedNormal.rg * 2.0 - 1.0) * _BumpScale;
                half z = max(0.15, packedNormal.b * 2.0 - 1.0);
                tangentSample = normalize(half3(xy, z));
            }
            else
            {
                tangentSample = UnpackNormal(packedNormal);
                tangentSample.xy *= _BumpScale;
                tangentSample = normalize(tangentSample);
            }
            half3 t = normalize(worldTangent);
            half3 b = worldBitangent * rsqrt(bitangentLenSq);
            return normalize(t * tangentSample.x + b * tangentSample.y + n * tangentSample.z);
        }

        void BuildWorldBasis(appdata_full v, out half3 worldNormal, out half3 worldTangent, out half3 worldBitangent)
        {
            worldNormal = UnityObjectToWorldNormal(v.normal);
            float tangentLenSq = dot(v.tangent.xyz, v.tangent.xyz);
            if (tangentLenSq > 1e-5)
            {
                worldTangent = UnityObjectToWorldDir(v.tangent.xyz);
                half tangentSign = v.tangent.w * unity_WorldTransformParams.w;
                worldBitangent = cross(worldNormal, worldTangent) * tangentSign;
            }
            else
            {
                worldTangent = half3(1, 0, 0);
                worldBitangent = half3(0, 0, 0);
            }
        }

        half3 SampleVinylAlbedo(float2 uvMain, fixed4 vertexColor)
        {
            half4 texSample = tex2D(_MainTex, uvMain);
            half3 vcol = lerp(half3(1, 1, 1), vertexColor.rgb, saturate(_UseVertexColor));
            return texSample.rgb * _Color.rgb * vcol;
        }

        half3 EvaluateVinylDirect(half3 albedo, half3 n, half3 v, half3 l, half3 lightColor, half atten, half shadowFloor)
        {
            half ndotlRaw = dot(n, l);
            half wrap = _Subsurface * 0.55;
            half wrapped = saturate((ndotlRaw + wrap) / (1.0 + wrap));
            half diffuseTerm = wrapped * (0.68 + 0.32 * wrapped);

            half terminator = smoothstep(-0.45, 0.08, ndotlRaw) * (1.0 - smoothstep(0.04, 0.64, ndotlRaw));
            half backScatter = saturate(-ndotlRaw) * 0.24;
            half3 sss = _SubsurfaceColor.rgb * (_Subsurface * (terminator * 0.62 + backScatter));

            half litMask = lerp(shadowFloor, 1.0, atten);
            half3 diffuse = albedo * (diffuseTerm * litMask) + albedo * sss * lerp(0.35, 1.0, atten);

            half3 h = normalize(l + v + half3(0, 1e-4, 0));
            half ndoth = saturate(dot(n, h));
            half ndotv = saturate(dot(n, v));
            half vdoth = saturate(dot(v, h));

            half roughness = clamp(_Roughness, 0.05, 1.0);
            half alpha = roughness * roughness;
            half alpha2 = max(0.0025, alpha * alpha);
            half denom = ndoth * ndoth * (alpha2 - 1.0) + 1.0;
            half dTerm = alpha2 / (3.14159265 * denom * denom + 1e-5);

            half oneMinusVh = 1.0 - vdoth;
            half oneMinusVh2 = oneMinusVh * oneMinusVh;
            half fTerm = 0.04 + 0.96 * (oneMinusVh2 * oneMinusVh2 * oneMinusVh);

            half k = (roughness + 1.0) * (roughness + 1.0) * 0.125;
            half gVis = (ndotv / (ndotv * (1.0 - k) + k)) * (saturate(ndotlRaw) / (saturate(ndotlRaw) * (1.0 - k) + k + 1e-4));
            half specScalar = min(1.25, dTerm * fTerm * gVis * 0.24) * smoothstep(-0.04, 0.16, ndotlRaw) * atten;

            return (diffuse + specScalar) * lightColor;
        }
        ENDCG

        Pass
        {
            Name "FORWARDBASE"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertBase
            #pragma fragment fragBase
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct VaryingsBase
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 worldNormal : TEXCOORD2;
                half3 worldTangent : TEXCOORD3;
                half3 worldBitangent : TEXCOORD4;
                half3 vertexLight : TEXCOORD5;
                SHADOW_COORDS(6)
                UNITY_FOG_COORDS(7)
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsBase vertBase(appdata_full v)
            {
                VaryingsBase o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(VaryingsBase, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv.xy = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.uv.zw = TRANSFORM_TEX(v.texcoord, _BumpMap);
                o.worldPos = worldPos;
                BuildWorldBasis(v, o.worldNormal, o.worldTangent, o.worldBitangent);
                o.color = v.color;

                o.vertexLight = half3(0, 0, 0);
                #ifdef VERTEXLIGHT_ON
                o.vertexLight = Shade4PointLights(
                    unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0,
                    unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb,
                    unity_4LightAtten0, worldPos, normalize(o.worldNormal));
                #endif

                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragBase(VaryingsBase i) : SV_Target
            {
                half3 albedo = SampleVinylAlbedo(i.uv.xy, i.color);
                half3 n = UnpackWorldNormalSafe(i.uv.zw, i.worldNormal, i.worldTangent, i.worldBitangent);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos + float3(0, 1e-5, 0));
                half3 l = normalize(_WorldSpaceLightPos0.xyz + float3(0, 1e-5, 0));

                half atten = LIGHT_ATTENUATION(i);
                half sunset = saturate(_Sunset);
                half evening = saturate(_Evening);

                half upFactor = saturate(n.y * 0.5 + 0.5);
                half3 daySky = lerp(half3(0.72, 0.65, 0.59), half3(0.84, 0.86, 0.90), upFactor);
                half3 sunsetSky = lerp(half3(0.72, 0.52, 0.44), half3(0.95, 0.74, 0.54), upFactor);
                half3 hemiDay = lerp(daySky, sunsetSky, sunset * 0.65);
                half3 nightSky = half3(0.34, 0.42, 0.60) + 0.14 * upFactor;
                half3 ambient = lerp(hemiDay, nightSky, evening) * 0.68 + ShadeSH9(half4(n, 1.0)) * 0.26;

                half3 keyLightColor = _LightColor0.rgb * lerp(half3(1, 1, 1), half3(1.06, 0.92, 0.78), sunset * 0.45);
                half3 direct = EvaluateVinylDirect(albedo, n, v, l, keyLightColor * 0.62, atten, 0.34);

                half3 rgb = albedo * (ambient + i.vertexLight * 0.85) + direct;

                half ndotv = saturate(dot(n, v));
                half fresnel = pow(1.0 - ndotv, 3.1);
                half3 rimColor = lerp(half3(1.0, 0.96, 0.90), half3(1.0, 0.77, 0.49), sunset);
                rimColor = lerp(rimColor, half3(0.72, 0.82, 1.0), evening * 0.65);
                half rimMask = (0.42 + 0.58 * upFactor) * lerp(0.55, 1.0, atten);
                rgb += rimColor * (fresnel * _RimStrength * rimMask * 0.55);

                if (evening > 0.001)
                {
                    float2 roomLocal = i.worldPos.xz - _ReadingRoom.xz;
                    half inside = saturate((5.3 - abs(roomLocal.y)) * 1.7) * saturate((7.7 - abs(roomLocal.x)) * 1.18);
                    half warmth = inside * saturate((4.1 - i.worldPos.y) * 0.65);
                    rgb += evening * warmth * albedo * half3(0.42, 0.29, 0.14);
                }

                if (_WalkerLampEye.w > 0.001)
                {
                    float3 eyePos = mul(UNITY_MATRIX_V, float4(i.worldPos, 1.0)).xyz;
                    float3 lampEyeSurface = float3(eyePos.xy, -eyePos.z);
                    float3 toLamp = _WalkerLampEye.xyz - lampEyeSurface;
                    float distSq = dot(toLamp, toLamp);
                    float reach = saturate(1.0 - distSq * _WalkerFrustum.z);
                    half3 eyeNormal = mul((float3x3)UNITY_MATRIX_V, n);
                    eyeNormal.z = -eyeNormal.z;
                    half lampFacing = saturate(dot(normalize(eyeNormal + half3(0, 1e-4, 0)), normalize(toLamp + float3(0, 1e-4, 0))) * 0.55 + 0.45);
                    float pool = reach * reach * lampFacing / (1.0 + 0.42 * distSq);
                    rgb += albedo * half3(1.0, 0.58, 0.18) * (_WalkerLampEye.w * pool * 0.62);
                }

                if (_Glow > 0.001)
                {
                    half glowBoost = _Glow * lerp(0.72, 1.35, evening);
                    rgb = lerp(rgb, max(rgb, albedo * (1.15 + 0.45 * evening)), saturate(_Glow));
                    rgb += albedo * (glowBoost * 0.35);
                }

                half3 shoulder = max(rgb - 0.92, 0.0);
                rgb -= shoulder * 0.46;

                fixed4 result = fixed4(rgb, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, result);

                if (_WalkMist.w > 0.5)
                {
                    float mistRange = length(i.worldPos.xz - _WalkMist.xy);
                    half bank = smoothstep(1.56, 14.08, mistRange) * 0.75 + smoothstep(10.0, 29.0, mistRange) * 0.25;
                    half3 haze = lerp(half3(0.842, 0.89, 0.899), half3(0.408, 0.52, 0.618), evening);
                    result.rgb = lerp(result.rgb, haze, bank * _WalkMist.z * (1.0 - 0.23 * saturate(_Glow * evening)));
                }

                return result;
            }
            ENDCG
        }

        Pass
        {
            Name "FORWARDADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend One One
            ZWrite Off
            ZTest LEqual

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertAdd
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog

            struct VaryingsAdd
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 worldNormal : TEXCOORD2;
                half3 worldTangent : TEXCOORD3;
                half3 worldBitangent : TEXCOORD4;
                LIGHTING_COORDS(5, 6)
                UNITY_FOG_COORDS(7)
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsAdd vertAdd(appdata_full v)
            {
                VaryingsAdd o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(VaryingsAdd, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv.xy = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.uv.zw = TRANSFORM_TEX(v.texcoord, _BumpMap);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                BuildWorldBasis(v, o.worldNormal, o.worldTangent, o.worldBitangent);
                o.color = v.color;

                TRANSFER_VERTEX_TO_FRAGMENT(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragAdd(VaryingsAdd i) : SV_Target
            {
                half3 albedo = SampleVinylAlbedo(i.uv.xy, i.color);
                half3 n = UnpackWorldNormalSafe(i.uv.zw, i.worldNormal, i.worldTangent, i.worldBitangent);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos + float3(0, 1e-5, 0));
                float3 lightVec = _WorldSpaceLightPos0.xyz - i.worldPos * _WorldSpaceLightPos0.w;
                half3 l = normalize(lightVec + float3(0, 1e-5, 0));

                half atten = LIGHT_ATTENUATION(i);
                half3 addRgb = EvaluateVinylDirect(albedo, n, v, l, _LightColor0.rgb, atten, 0.0);

                fixed4 result = fixed4(addRgb, 1.0);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, fixed4(0, 0, 0, 0));
                return result;
            }
            ENDCG
        }

        Pass
        {
            Name "SHADOWCASTER"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing

            struct VaryingsShadow
            {
                V2F_SHADOW_CASTER;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsShadow vertShadow(appdata_base v)
            {
                VaryingsShadow o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(VaryingsShadow, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(VaryingsShadow i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
