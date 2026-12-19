Shader "Underfoot/Oak Radiance"
{
    Properties
    {
        _Radiance ("Light", Float) = 0
        _Unfurl ("Open petals", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Radiance, _Unfurl;
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(appdata_base v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                // An unfurling leaf rosette with a fine vein down every petal.
                // All motion follows the actual spell clock, including pause.
                float r = length(i.uv) / lerp(.56, 1, _Unfurl);
                float angle = atan2(i.uv.y, i.uv.x + .00001) + .24 * r - .17 * _Unfurl;
                float lobes = saturate(.5 + .5 * cos(angle * 8));
                float filaments = saturate(.5 + .5 * cos(angle * 24));
                float petal = smoothstep(.35, .95, lobes) * (1 - smoothstep(.22, .66, r));
                float vein = pow(lobes, 24) * (1 - smoothstep(.18, .95, r));
                float ray = pow(filaments, 12) * (1 - smoothstep(.15, .81, r));
                float haze = pow(saturate(1 - r), 4.4) * .62;
                half3 colour = half3(.39, .91, .87) * (haze + .16 * petal);
                colour += half3(1, .56, .18) * (.62 * vein + .14 * ray + .42 * haze);
                return half4(colour * _Radiance, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
