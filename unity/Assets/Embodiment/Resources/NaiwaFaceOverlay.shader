Shader "OpenCampus/NaiwaFaceOverlay"
{
    Properties
    {
        _MainTex ("Expression Sheet", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Opacity ("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent+5"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
        }
        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Offset -3, -3

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"

        sampler2D _MainTex;
        float4 _MainTex_ST;
        half4 _Color;
        half _Opacity;

        half _Sunset;
        half _Evening;
        float4 _ReadingRoom;
        float4 _WalkMist;
        float4 _WalkerLampEye;
        float4 _WalkerFrustum;

        half3 EvaluateSoftVinylDirect(half3 albedo, half3 n, half3 l, half3 lightColor, half atten)
        {
            const half subsurface = 0.35;
            const half3 subsurfaceTint = half3(1.0, 0.72, 0.45);

            half ndotlRaw = dot(n, l);
            half wrap = subsurface * 0.55;
            half wrapped = saturate((ndotlRaw + wrap) / (1.0 + wrap));
            half diffuseTerm = wrapped * (0.68 + 0.32 * wrapped);

            half terminator = smoothstep(-0.45, 0.08, ndotlRaw) * (1.0 - smoothstep(0.04, 0.64, ndotlRaw));
            half backScatter = saturate(-ndotlRaw) * 0.24;
            half3 sss = subsurfaceTint * (subsurface * (terminator * 0.62 + backScatter));

            half3 diffuse = albedo * (diffuseTerm * atten) + albedo * sss * lerp(0.35, 1.0, atten);
            return diffuse * lightColor;
        }
        ENDCG

        Pass
        {
            Name "FORWARDBASE"
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -3, -3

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
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 worldNormal : TEXCOORD2;
                half3 vertexLight : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsBase vertBase(appdata_base v)
            {
                VaryingsBase o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(VaryingsBase, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.worldPos = worldPos;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);

                o.vertexLight = half3(0, 0, 0);
                #ifdef VERTEXLIGHT_ON
                o.vertexLight = Shade4PointLights(
                    unity_4LightPosX0, unity_4LightPosY0, unity_4LightPosZ0,
                    unity_LightColor[0].rgb, unity_LightColor[1].rgb, unity_LightColor[2].rgb, unity_LightColor[3].rgb,
                    unity_4LightAtten0, worldPos, normalize(o.worldNormal));
                #endif

                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragBase(VaryingsBase i) : SV_Target
            {
                half4 texSample = tex2D(_MainTex, i.uv);
                half alpha = saturate(texSample.a * _Color.a * _Opacity);
                clip(alpha - 0.002);

                half3 albedo = texSample.rgb * _Color.rgb;
                half3 n = normalize(i.worldNormal);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos + float3(0, 1e-5, 0));
                half3 l = normalize(_WorldSpaceLightPos0.xyz + float3(0, 1e-5, 0));

                half sunset = saturate(_Sunset);
                half evening = saturate(_Evening);

                half upFactor = saturate(n.y * 0.5 + 0.5);
                half3 daySky = lerp(half3(0.58, 0.49, 0.45), half3(0.76, 0.79, 0.84), upFactor);
                half3 sunsetSky = lerp(half3(0.64, 0.44, 0.36), half3(0.92, 0.69, 0.48), upFactor);
                half3 hemiDay = lerp(daySky, sunsetSky, sunset * 0.65);
                half3 nightSky = half3(0.30, 0.38, 0.56) + 0.12 * upFactor;
                half3 ambient = lerp(hemiDay, nightSky, evening) * 0.64 + ShadeSH9(half4(n, 1.0)) * 0.28;

                half3 keyLightColor = _LightColor0.rgb * lerp(half3(1, 1, 1), half3(1.06, 0.92, 0.78), sunset * 0.45);
                half3 direct = EvaluateSoftVinylDirect(albedo, n, l, keyLightColor * 0.68, 1.0);

                half3 rgb = albedo * (ambient + i.vertexLight * 0.85) + direct;

                half ndotv = saturate(dot(n, v));
                half fresnel = pow(1.0 - ndotv, 3.1);
                half3 rimColor = lerp(half3(1.0, 0.96, 0.90), half3(1.0, 0.77, 0.49), sunset);
                rimColor = lerp(rimColor, half3(0.72, 0.82, 1.0), evening * 0.65);
                half rimMask = 0.42 + 0.58 * upFactor;
                rgb += rimColor * (fresnel * 0.22 * rimMask * 0.50);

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

                half3 shoulder = max(rgb - 0.92, 0.0);
                rgb -= shoulder * 0.46;

                fixed4 result = fixed4(rgb, alpha);
                UNITY_APPLY_FOG(i.fogCoord, result);

                if (_WalkMist.w > 0.5)
                {
                    float mistRange = length(i.worldPos.xz - _WalkMist.xy);
                    half bank = smoothstep(1.56, 14.08, mistRange) * 0.75 + smoothstep(10.0, 29.0, mistRange) * 0.25;
                    half3 haze = lerp(half3(0.842, 0.89, 0.899), half3(0.408, 0.52, 0.618), evening);
                    result.rgb = lerp(result.rgb, haze, bank * _WalkMist.z);
                }

                return result;
            }
            ENDCG
        }

        Pass
        {
            Name "FORWARDADD"
            Tags { "LightMode"="ForwardAdd" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            Offset -3, -3

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertAdd
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd
            #pragma multi_compile_fog

            struct VaryingsAdd
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half3 worldNormal : TEXCOORD2;
                LIGHTING_COORDS(3, 4)
                UNITY_FOG_COORDS(5)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            VaryingsAdd vertAdd(appdata_base v)
            {
                VaryingsAdd o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(VaryingsAdd, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);

                TRANSFER_VERTEX_TO_FRAGMENT(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragAdd(VaryingsAdd i) : SV_Target
            {
                half4 texSample = tex2D(_MainTex, i.uv);
                half alpha = saturate(texSample.a * _Color.a * _Opacity);
                clip(alpha - 0.002);

                half3 albedo = texSample.rgb * _Color.rgb;
                half3 n = normalize(i.worldNormal);
                float3 lightVec = _WorldSpaceLightPos0.xyz - i.worldPos * _WorldSpaceLightPos0.w;
                half3 l = normalize(lightVec + float3(0, 1e-5, 0));

                half atten = LIGHT_ATTENUATION(i);
                half3 addRgb = EvaluateSoftVinylDirect(albedo, n, l, _LightColor0.rgb, atten);

                fixed4 result = fixed4(addRgb, alpha);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, result, fixed4(0, 0, 0, 0));
                return result;
            }
            ENDCG
        }
    }
    FallBack Off
}
