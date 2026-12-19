Shader "Underfoot/Storybook Cloth"
{
    Properties
    {
        _Ink ("Woodland pigments", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _Ink;
        struct Input { float2 uv_Ink; float4 color : COLOR; float3 worldPos; float3 worldNormal; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // Pigment follows the cloth through the change in scale. Vertex alpha
            // distinguishes matte wool, polished details and the lantern's glass.
            half4 ink = tex2D(_Ink, IN.uv_Ink);
            half3 dye = IN.color.rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
                dye = GammaToLinearSpace(dye);
            #endif
            half shine = saturate(IN.color.a * 1.5);
            half grain = (ink.g - .5) * .58 + ink.a * .28;
            half3 painted = dye * (1 + grain * (1 - shine));
            half edge = 1 - saturate(dot(normalize(UnityWorldSpaceViewDir(IN.worldPos)), normalize(IN.worldNormal)));
            o.Albedo = painted;
            o.Smoothness = .15 + shine * .55;
            o.Emission = painted * (.16 + .32 * edge * edge + 2.4 * step(.95, IN.color.a));
        }
        ENDCG
    }
    Fallback "Diffuse"
}
