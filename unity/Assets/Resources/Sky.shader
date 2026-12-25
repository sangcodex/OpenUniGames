Shader "Foldbook/Backdrop"
{
    Properties
    {
        _Horizon ("Horizon",Color)=(1,.902,.843,1)
        _High ("Zenith",Color)=(.45,.77,.87,1)
        _Middle ("Middle",Color)=(1,1,1,1)
        _CloudInk ("Cloud",Color)=(1,1,1,1)
        _CloudEdge ("Cloud rim",Color)=(1,1,1,1)
        _Orb ("Disc direction and radius",Vector)=(0,0,0,0)
        _Features ("Stars, crescent, aurora, overcast",Vector)=(0,0,0,0)
        _MainTex ("Sky paper",2D)="gray" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Horizon,_High;
            sampler2D _MainTex;
            half4 _Middle,_CloudInk,_CloudEdge,_Features;
            float4 _Orb;
            struct Sky
            {
                float4 pos:SV_POSITION;
                float3 direction:TEXCOORD0;
            };
            Sky vert(appdata_base v)
            {
                Sky o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.direction=v.vertex.xyz;
                return o;
            }
            // Each strip wraps an integer number of times around the sky.
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }

            // Rounded paper offcuts, with a thin strip of light along each upper edge.
            half3 cloudRow(half3 sky, float az, float y, float count, float height, float size, float drift, half opacity)
            {
                float u=frac(az+drift)*count;
                float seed=hash(float2(floor(u),count));
                float x=frac(u)-.5;
                float v=(y-height-(seed-.5)*.155)/size;
                x*=1.2-seed*.28;
                v+=x*(seed-.5)*.55;
                float peak=.42+.40*seed;
                float a=length(float2((x+.06)*3.9,v)) - peak;
                float b=length(float2((x-.134)*4.8,v+.08)) - .53;
                float c=length(float2((x+.226)*6.6,v+.12)) - .41;
                float d=min(min(a,b),c);
                d=max(d,-v-.20);
                d=min(d,length(float2(x*2.32,(v+.19)*6.9))-1);
                float aa=max(.017,.6*fwidth(d));
                half fill=1-smoothstep(-aa,aa,d);
                half rim=smoothstep(-.13,.005,d)*smoothstep(-.17,.14,v);
                half3 ink=lerp(_CloudInk.rgb,_CloudEdge.rgb,.18+.36*v+rim*.52);
                return lerp(sky,ink,fill*opacity);
            }

            half stars(float3 q)
            {
                // Stereographic projection keeps the poles free of seams.
                float2 p=q.xz*(67/(1+max(0,q.y)));
                float2 cell=floor(p);
                float n=hash(cell);
                float2 d=abs(frac(p)-.2-.60*float2(hash(cell+23),hash(cell+71)));
                float r=.019+.035*n;
                float aa=max(.006,.48*fwidth(p.x)+.48*fwidth(p.y));
                float light=1-smoothstep(r-aa,r+aa,length(d));
                float flare=saturate(1-min(d.x,d.y)*36-max(d.x,d.y)*5.6);
                return (light+step(.976,n)*flare)*smoothstep(.48,.99,n)*(.78+.22*sin(_Time.y*1.7+n*87));
            }

            half3 curtain(float angle, float y, float time)
            {
                float curve=.21+.073*sin(angle*4+time)+.082*sin(angle*2-time)+.024*sin(angle*11+time);
                float h=y-curve;
                float fold=angle+.19*sin(angle*3+time)+h*.09;
                float silk=.74+.12*sin(fold*47+time)+.07*sin(fold*133)+.07*sin(fold*218-time);
                float glow=smoothstep(-.04,.014,h)*exp2(-max(0,h)*8.4);
                half3 tint=lerp(half3(.08,.94,.69),half3(.59,.24,.94),smoothstep(.012,.23,h));
                return tint*glow*silk*(.67+.23*sin(angle*5-time));
            }

            half3 painted(float3 q, float angle)
            {
                float y=q.y;
                float az=angle*.15915494;
                float time=_Time.y;
                half clear=1-_Features.w;
                half3 rgb=lerp(_Horizon.rgb,_Middle.rgb,smoothstep(-.04,.255,y));
                rgb=lerp(rgb,_High.rgb,smoothstep(.19,.60,y));
                if (_Features.x>0)
                    rgb+=stars(q)*_Features.x*clear*clear*smoothstep(.06,.32,y)*half3(.94,.93,1);
                if (_Features.z>0)
                    rgb+=clear*(curtain(angle,y,time*.14)+.51*curtain(angle+2.6,y-.15,-time*.09));

                float dist=distance(q,_Orb.xyz)/_Orb.w;
                float aa=max(.005,.6*fwidth(dist));
                half disc=1-smoothstep(1-aa,1+aa,dist);
                if (_Features.y>0)
                {
                    float3 offset=normalize(_Orb.xyz+float3(.45,.27,0)*_Orb.w);
                    disc*=smoothstep(.96-aa,.96+aa,distance(q,offset)/_Orb.w);
                }
                half moon=step(.1,_Features.x);
                half3 glow=lerp(half3(1,.65,.23),half3(.48,.70,1),moon);
                rgb+=glow*clear*(.36*exp2(-dist*.63)+.10*(1-smoothstep(1.05,1.65,dist)));
                rgb=lerp(rgb,lerp(half3(1,1,.78),half3(1,.985,.88),moon),disc*clear);

                float scale=1+_Features.w*.64;
                half opacity=lerp(.84,.44,moon)+_Features.w*.15;
                rgb=cloudRow(rgb,az,y,13,.39,.054*scale,.014+time*.00031,opacity*.66);
                rgb=cloudRow(rgb,az,y,8,.225,.088*scale,.066+time*.00048,opacity);
                rgb=cloudRow(rgb,az,y,11,.115,.067*scale,.017+time*.00072,opacity);
                float ridge=.057+.023*sin(7*angle)+.016*sin(17*angle+.65*sin(5*angle));
                rgb=lerp(rgb,lerp(_Horizon.rgb,_CloudInk.rgb,.34)*.93,1-smoothstep(ridge,ridge+.003,y));
                float nearRidge=.017+.023*sin(10*angle+1.2)+.012*sin(23*angle);
                return lerp(rgb,lerp(_Horizon.rgb,_CloudInk.rgb,.52)*.84,1-smoothstep(nearRidge,nearRidge+.003,y));
            }

            fixed4 frag(Sky s):SV_Target
            {
                float3 q=normalize(s.direction);
                half up=smoothstep(-.15,.63,q.y);
                half3 rgb=lerp(_Horizon.rgb,_High.rgb,up);
                float angle=atan2(q.x,q.z)*.15915494;
                half2 pulp=tex2D(_MainTex,float2(angle*19,q.y*3.6)).rg-.5;
                if (_Orb.w>0)
                    return fixed4(painted(q,angle*6.2831853)+(pulp.r+pulp.g)*.037,1);
                rgb+=(pulp.r+pulp.g)*.037;
                float2 uv=float2(angle*13,q.y*1.983);
                float scallop=sin(uv.x*4+.42*sin(uv.x*11))*.026+sin(uv.x*2.733)*.064;
                float first=.092+scallop;
                half ribbon=smoothstep(first+.004,first,q.y);
                rgb=lerp(rgb,_Horizon.rgb*half3(.82,.893,.89),.37*ribbon);
                float second=.042+sin(uv.x*7.4+.35)*.026+sin(uv.x*2)*.043;
                rgb=lerp(rgb,_Horizon.rgb*half3(.73,.83,.81),.36*smoothstep(second+.005,second,q.y));
                return fixed4(rgb,1);
            }
            ENDCG
        }
    }
}
