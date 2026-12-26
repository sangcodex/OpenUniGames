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
        _SurfaceMap ("Linear Surface Map", 2D) = "white" {}
        [Enum(Off,0,Occlusion,1,OpenCampus,2,MetallicRoughness,3)] _SurfaceLayout ("Surface Layout", Float) = 0
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 1
        _Roughness ("Roughness", Range(0.05, 1)) = 0.36
        _Subsurface ("Warm Wrap", Range(0, 1)) = 0.42
        _SubsurfaceColor ("Subsurface Tint", Color) = (1, 0.78, 0.54, 1)
        _RimStrength ("Rim", Range(0, 1)) = 0.30
        _PaperEdge ("Soft Paper Edge", Range(0, 1)) = 0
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
        sampler2D _SurfaceMap;
        float4 _SurfaceMap_ST;
        half _SurfaceLayout;
        half _OcclusionStrength;

        half4 _Color;
        half _BumpScale;
        half _HasNormalMap;
        half _NormalIsRgb;
        half _Roughness;
        half _Subsurface;
        half4 _SubsurfaceColor;
        half _RimStrength;
        half _PaperEdge;
        half _Glow;
        half _UseVertexColor;

        half _Sunset;
        half _Evening;
        float4 _VinylStudio;
        float4 _ReadingRoom;
        float4 _WalkMist;
        float4 _WalkerLampEye;
        float4 _WalkerFrustum;

        half3 UnpackWorldNormalSafe(float2 uv, half3 worldNormal, half3 worldTangent, half3 worldBitangent)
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
            half4 packedNormal = tex2D(_BumpMap, TRANSFORM_TEX(uv, _BumpMap));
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

        struct VinylSurface
        {
            half ao;
            half roughness;
            half curvature;
            half wrap;
        };

        VinylSurface ReadVinylSurface(float2 uv)
        {
            VinylSurface surface;
            surface.ao = 1.0;
            surface.roughness = _Roughness;
            surface.curvature = 0.0;
            surface.wrap = _Subsurface;
            if (_SurfaceLayout > 0.5)
            {
                // A single UV0 fetch. Ordinary glTF occlusion defines only R.
                half4 data = tex2D(_SurfaceMap, TRANSFORM_TEX(uv, _SurfaceMap));
                surface.ao = lerp(1.0, data.r, _OcclusionStrength);
                if (_SurfaceLayout > 2.5)
                {
                    surface.roughness *= data.g;
                }
                else if (_SurfaceLayout > 1.5)
                {
                    // OpenCampus.Surface.v1 uses absolute roughness and linear,
                    // independent channels. Alpha is the thin-surface response.
                    surface.roughness = data.g;
                    surface.curvature = data.b * 2.0 - 1.0;
                    surface.wrap *= saturate(data.a * 2.4);
                }
            }
            surface.roughness = clamp(surface.roughness, 0.05, 1.0);
            return surface;
        }

        half InsideVinylStudio(float3 worldPos)
        {
            // Squared bounds follow the movable ClubStudio. A zero radius disables it.
            float3 delta = worldPos - _VinylStudio.xyz;
            return saturate(_VinylStudio.w - dot(delta, delta));
        }

        half3 EvaluateVinylDirect(VinylSurface surface, half3 albedo, half3 n, half3 v, half3 l,
                                  half3 lightColor, half atten, half shadowFloor)
        {
            half ndotlRaw = dot(n, l);
            half wrap = surface.wrap * 0.55;
            half wrapped = saturate((ndotlRaw + wrap) / (1.0 + wrap));
            half diffuseTerm = wrapped * (0.68 + 0.32 * wrapped);

            half terminator = smoothstep(-0.45, 0.08, ndotlRaw) * (1.0 - smoothstep(0.04, 0.64, ndotlRaw));
            half backScatter = saturate(-ndotlRaw) * 0.38;
            half3 sss = _SubsurfaceColor.rgb * (surface.wrap * (terminator * 0.72 + backScatter));

            half litMask = lerp(shadowFloor, 1.0, atten);
            // A local light contributes nothing outside its range, including warm wrap.
            half3 diffuse = albedo * (diffuseTerm + sss) * litMask;

            half3 h = normalize(l + v + half3(0, 1e-4, 0));
            half ndoth = saturate(dot(n, h));
            half ndotv = saturate(dot(n, v));
            half vdoth = saturate(dot(v, h));

            half roughness = surface.roughness;
            // The GGX denominator for glossy lenses can underflow mediump.
            float alpha = roughness * roughness;
            float alpha2 = max(0.001, alpha * alpha);
            float denom = ndoth * ndoth * (alpha2 - 1.0) + 1.0;
            float dTerm = alpha2 / (3.14159265 * denom * denom + 1e-6);

            half oneMinusVh = 1.0 - vdoth;
            half oneMinusVh2 = oneMinusVh * oneMinusVh;
            half fTerm = 0.04 + 0.96 * (oneMinusVh2 * oneMinusVh2 * oneMinusVh);

            half k = (roughness + 1.0) * (roughness + 1.0) * 0.125;
            half gVis = (ndotv / (ndotv * (1.0 - k) + k)) * (saturate(ndotlRaw) / (saturate(ndotlRaw) * (1.0 - k) + k + 1e-4));
            half highlight = dTerm * fTerm * gVis * 0.29;
            half specScalar = highlight / (1.0 + highlight) * smoothstep(-0.04, 0.16, ndotlRaw) * atten;

            return (diffuse + specScalar) * lightColor * lerp(0.84, 1.0, surface.ao);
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
                o.uv.zw = v.texcoord.xy;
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
                VinylSurface surface = ReadVinylSurface(i.uv.zw);
                half3 n = UnpackWorldNormalSafe(i.uv.zw, i.worldNormal, i.worldTangent, i.worldBitangent);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos + float3(0, 1e-5, 0));
                half3 l = normalize(_WorldSpaceLightPos0.xyz + float3(0, 1e-5, 0));

                half atten = LIGHT_ATTENUATION(i);
                half studio = InsideVinylStudio(i.worldPos);
                half evening = saturate(_Evening) * (1.0 - studio);
                half sunset = saturate(_Sunset) * (1.0 - studio - evening);

                half upFactor = saturate(n.y * 0.5 + 0.5);
                // Complement the amber key at dusk. Keep the room's pendants
                // independent of the outdoor clock and reserve headroom for them.
                half3 ground = lerp(half3(0.44, 0.36, 0.32), half3(0.45, 0.31, 0.28), sunset);
                half3 sky = lerp(half3(0.63, 0.60, 0.60), half3(0.68, 0.56, 0.57), sunset);
                ground = lerp(ground, half3(0.25, 0.21, 0.28), evening);
                sky = lerp(sky, half3(0.39, 0.45, 0.64), evening);
                ground = lerp(ground, half3(0.45, 0.38, 0.34), studio);
                sky = lerp(sky, half3(0.56, 0.52, 0.49), studio);
                half3 ambient = lerp(ground, sky, upFactor) + max(0.0, ShadeSH9(half4(n, 1.0))) * 0.22;
                ambient *= lerp(0.58, 1.0, surface.ao);

                half3 keyLight = _LightColor0.rgb * lerp(0.62, 0.20, studio);
                half3 direct = EvaluateVinylDirect(surface, albedo, n, v, l, keyLight, atten, 0.34);
                half3 rgb = albedo * (ambient + i.vertexLight * lerp(0.85, 0.30, studio)) + direct;

                half ndotv = saturate(dot(n, v));
                half edge = 1.0 - ndotv;
                half fresnel = edge * edge * edge;
                half3 rimColor = lerp(half3(1.0, 0.96, 0.90), half3(1.0, 0.77, 0.49), sunset);
                rimColor = lerp(rimColor, half3(0.61, 0.78, 1.0), evening);
                rimColor = lerp(rimColor, half3(1.0, 0.86, 0.68), studio);
                half rimMask = (0.38 + 0.62 * upFactor) * lerp(0.55, 1.0, atten);
                rimMask *= (1.0 + 0.36 * surface.curvature) * surface.ao;
                rgb += rimColor * (fresnel * _RimStrength * rimMask * (0.67 + 0.39 * evening));
                // Optional inner ink line, using the existing view angle and pass.
                rgb *= 1.0 - _PaperEdge * 0.32 * smoothstep(0.72, 0.99, edge);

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

                half3 shoulder = max(rgb - lerp(0.82, 0.60, studio), 0.0);
                rgb -= shoulder * lerp(1.0 - (1.0 / (1.0 + shoulder * 5.5)), 0.46, saturate(_Glow));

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
                o.uv.zw = v.texcoord.xy;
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
                VinylSurface surface = ReadVinylSurface(i.uv.zw);
                half3 n = UnpackWorldNormalSafe(i.uv.zw, i.worldNormal, i.worldTangent, i.worldBitangent);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos + float3(0, 1e-5, 0));
                float3 lightVec = _WorldSpaceLightPos0.xyz - i.worldPos * _WorldSpaceLightPos0.w;
                half3 l = normalize(lightVec + float3(0, 1e-5, 0));

                half atten = LIGHT_ATTENUATION(i);
                half gain = lerp(1.0, 0.24, InsideVinylStudio(i.worldPos));
                half3 addRgb = EvaluateVinylDirect(surface, albedo, n, v, l, _LightColor0.rgb * gain, atten, 0.0);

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
