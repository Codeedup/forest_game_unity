Shader "Underfoot/Painted Woodland"
{
    // World-space pigment layers keep the painting continuous across the combined meshes
    // and across unwrapped procedural roots. The tile includes its own mip chain for tiny views.
    Properties
    {
        _Color ("Ground pigment", Color) = (1,1,1,1)
        _Ink ("Bark, moss, canopy dapples, flecks", 2D) = "white" {}
        _Scale ("Repeats per metre", Float) = 1
        _Bark ("Wood grain", Range(0,1)) = 0
        _Sunlight ("Under the canopy", Range(0,1)) = 1
        _Glossiness ("Smoothness", Range(0,1)) = .12
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _Ink;
        half4 _Color;
        half _Scale, _Bark, _Sunlight, _Glossiness;
        struct Input { float3 worldPos; float3 worldNormal; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos * _Scale;
            half3 w = abs(IN.worldNormal);
            w *= w;
            w *= w;
            w /= max(.001, w.x + w.y + w.z);
            half4 ink = tex2D(_Ink, p.zy) * w.x + tex2D(_Ink, p.xz) * w.y + tex2D(_Ink, p.xy) * w.z;
            // Large-scale variegation breaks up repetition and pulls the warm and cool washes apart.
            half4 wash = tex2D(_Ink, float2(p.x + p.z * .7, p.y - p.z * .6) * .31);
            half dry = smoothstep(.36, .65, wash.g * .6 + ink.g * .4);
            half3 pigment = lerp(half3(.72,.89,1.03), half3(1.31,1.07,.79), dry);
            half grain = lerp(ink.g, ink.r, _Bark);
            pigment *= .44 + 1.1 * grain + .43 * ink.a;
            // A fixed projection in the direction of the key light. No dancing noise or frame dependence.
            half sun = tex2D(_Ink, (IN.worldPos.xz - IN.worldPos.y * float2(.76,.97)) * .22).b;
            half light = _Sunlight * smoothstep(.34,.78,sun);
            half3 painted = _Color.rgb * pigment;
            o.Albedo = painted * (1 - .12 * _Sunlight + .33 * light);
            o.Emission = painted * (half3(.105,.088,.069) + half3(.55,.32,.11) * light);
            o.Smoothness = _Glossiness * (.65 + ink.g * .55);
            o.Occlusion = saturate(.48 + grain);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
