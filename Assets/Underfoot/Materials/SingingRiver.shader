Shader "Underfoot/Singing River"
{
    Properties
    {
        _Color ("Lagoon", Color) = (.09, .4, .46, 1)
        _Front ("Leading edge", Float) = .68
        _Seep ("Flow through gaps", Range(0,1)) = 0
        _Sparkle ("Light", Range(0,1)) = 1
        _Surge ("Song crest", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard vertex:vert addshadow
        #pragma target 3.0
        half4 _Color;
        float _Front, _Seep, _Sparkle, _Surge;
        struct Input { float2 river; };
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.river = v.texcoord.xy;
            float water = smoothstep(-.10, .035, o.river.y - _Front);
            v.vertex.y -= .049 * (1 - water) * (1 - _Seep * .6);
            v.vertex.y += .003 * sin(o.river.y * 15 + _Time.y * 2.8) * water;
        }
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float x = i.river.y;
            float t = _Time.y;
            float side = abs(i.river.x - .5) * 2;
            float strand = .024*sin(x*22 + i.river.x*18 + t*1.4);
            float wave = x - _Front + strand;
            float water = smoothstep(-.11, .04, wave);
            float edge = 1 - smoothstep(.0,.095,abs(wave));
            float trickle = saturate(1 - side * 2.6 + .3 * sin(x*14));
            float wet = max(water, trickle * (.24 + _Seep));
            float across = i.river.x * 52 + sin(x*6 + t) + strand*21;
            float flow = x * 17 + t * 3.6;
            float lace = sin(across + 1.7*sin(flow*.6)) + .65*sin(across*1.8 - flow*.8) + .52*cos(flow);
            float foam = smoothstep(1.35, 2.15, lace) + smoothstep(.82,.94,side + strand);
            float pool = .53 + .16 * sin(across*.36 + flow*.22) + .1*cos(flow + across*.3);
            float3 silt = lerp(float3(.052,.038,.033),float3(.135,.096,.058),pool);
            o.Albedo = lerp(silt, _Color.rgb * (.52 + pool) + foam*.19, wet);
            o.Smoothness = lerp(.22,.62,wet);
            o.Emission = wet * (float3(.018,.21,.26) * pool + float3(.21,.73,.68) * foam * (.25 + .44 * _Sparkle));
            o.Emission += (1-step(.65,_Front)) * edge * float3(.31,1.1,.83) * (.32 + _Sparkle);
            // A gold rim on the returning tide trails into ribbons of light.
            float wake = 1 - smoothstep(.0, .67, abs(wave - .19));
            float ribbon = smoothstep(.49, 1.7, lace);
            o.Emission += _Surge * (float3(2.35, 1.25, .33) * edge +
                wet * wake * (float3(.03, .32, .41) + ribbon * float3(1.44, 1.05, .39)));
        }
        ENDCG
    }
    Fallback "Diffuse"
}
