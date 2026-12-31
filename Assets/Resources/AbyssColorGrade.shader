Shader "UI/EmberAbyss/CinematicGrade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        _HdrEnabled ("FP16 tonemap", Float) = 0
        _GradeStrength ("Grade Strength", Range(0,1)) = 0.72
        _VignetteStrength ("Vignette Strength", Range(0,0.12)) = 0.045
        _BloomStrength ("Bloom Strength", Range(0,0.25)) = 0
        _AbyssTone ("Abyss Tone", Range(0,1)) = 0.5
        _EmberHeat ("Ember Heat", Range(0,1)) = 0
        _OpenArena ("Open Arena", Float) = 0
        _OpenShadowGrade ("Open arena shadow strength", Range(0,1)) = 1
        _SanityVeil ("Sanity veil",Range(0,1))=0
        [HideInInspector] _ShotLens ("Aperture",Vector)=(0,0,0,0)
        [HideInInspector] _HitLens ("Impact",Vector)=(0,0,0,0)
        [HideInInspector] _ShotHue ("Aperture tint",Vector)=(0,0,0,0)
        [HideInInspector] _HitHue ("Impact tint",Vector)=(0,0,0,0)
    }

    // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass { Name "EmberURP"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local __ EMBER_DESKTOP_GLOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_TexelSize; float4 _Color; float _HdrEnabled, _GradeStrength, _VignetteStrength, _BloomStrength, _AbyssTone, _EmberHeat, _OpenArena, _OpenShadowGrade, _SanityVeil;
            float4 _ShotLens, _HitLens, _ShotHue, _HitHue;
            CBUFFER_END

            // Anamorphic streak plus peripheral scatter. Preserve the target's centre.
            float3 emberFlare(float2 uv,float aspect,float4 lens,float3 hue){
                float2 d=(uv-lens.xy)*float2(aspect,1);
                float r2=dot(d,d);
                float halo=rcp(1+230*r2);
                float streak=rcp(1+dot(d*d,float2(45,18000)));
                float mask=smoothstep(.00009,.0014,r2)*(1-smoothstep(.036,.16,r2));
                return hue*lens.z*mask*(.082*halo+.14*streak);
            }

            struct appdata_t
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float3 GlowTap(float2 uv)
            {
                float2 safeUv = clamp(uv, float2(0.0, 0.0), float2(1.0, 1.0));
                float3 sampleColor = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex, safeUv).rgb;
                float peak = max(sampleColor.r, max(sampleColor.g, sampleColor.b));
                return sampleColor * smoothstep(0.72, 0.96, peak);
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 source = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex, i.uv);
                float3 color = max(source.rgb, float3(0.0, 0.0, 0.0));
                float grade = saturate(_GradeStrength);
                float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));

                // Restrained contrast and saturation retain the original artwork,
                // while separating warm ember highlights from cool abyss shadows.
                color = lerp(luminance.xxx, color, 1.0 + 0.075 * grade);
                color += (saturate(color)-0.5) * saturate(color) * (1.0-saturate(color)) * (0.25 * grade);

                float shadows = 1.0 - smoothstep(0.08, 0.58, luminance);
                float highlights = smoothstep(0.45, 0.92, luminance);
                float abyss = saturate(_AbyssTone);
                float heat = saturate(_EmberHeat);

                color += float3(-0.005, 0.002, 0.010) * shadows * abyss * grade * (1-saturate(_OpenArena));
                // Only neutral/shadow energy is reduced; saturated eyes and
                // projectile/telegraph highlights retain their original hue and power.
                float peakForShadow=max(color.r,max(color.g,color.b));
                float shadowMask=1-smoothstep(0.06,0.28,peakForShadow);
                color *= lerp(1.0, _OpenShadowGrade, shadowMask * _OpenArena);
                color += float3(0.012, 0.002, -0.007) * highlights * grade;
                color += float3(0.020, 0.002, -0.012) * highlights * heat * grade;

                // Four-tap selective glow is reserved for desktop High quality.
                // Mobile and lower presets skip every extra texture sample.
                #if defined(EMBER_DESKTOP_GLOW)
                if (_BloomStrength > 0.001)
                {
                    float2 offset = _MainTex_TexelSize.xy * 5.0;
                    float3 glow = GlowTap(i.uv + float2(offset.x, 0.0));
                    glow += GlowTap(i.uv - float2(offset.x, 0.0));
                    glow += GlowTap(i.uv + float2(0.0, offset.y));
                    glow += GlowTap(i.uv - float2(0.0, offset.y));
                    color += glow * (0.25 * _BloomStrength);
                }

                #endif

                // URP already applies its ACES transform. Only a raw FP16 input
                // gets an ACES-inspired shoulder; do not tone-map URP a second time.
                color=max(color,0.0);
                float peak=max(color.r,max(color.g,color.b));
                if(_HdrEnabled>.5) {
                    // ACES fit at the peak, preserving ember and ward hue without
                    // crushing shadow detail or changing the authored midtones.
                    float x=min(peak,64.0);
                    float aces=saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));
                    float mapped=lerp(peak,aces,smoothstep(.35,.85,peak));
                    color *= peak>0.00001?mapped/peak:1.0;
                } else {
                    // Grade additions must not clip already display-referred input.
                    float excess=max(0.0,peak-.90);
                    float mapped=peak<=.90?peak:.90+.10*excess/(excess+.10);
                    color *= peak>0.00001?mapped/peak:1.0;
                }
                float aspect = _MainTex_TexelSize.z / max(_MainTex_TexelSize.w, 1.0);
                float2 centered = (i.uv - 0.5) * float2(min(aspect, 2.4), 1.0);
                float edge = smoothstep(0.28, 0.92, dot(centered, centered));
                color *= 1.0 - edge * _VignetteStrength * grade;
                // Organic uneven peripheral shadow, no additional texture samples or camera distortion.
                float ripple=0.035*sin(centered.x*13.0+centered.y*11.0+_Time.y*1.4);
                float sanityEdge=smoothstep(.48,.95,dot(centered,centered)+ripple);
                color*=1.0-sanityEdge*saturate(_SanityVeil)*.13;

                if(_ShotLens.z+_HitLens.z>0){
                    float3 flare=emberFlare(i.uv,aspect,_HitLens,_HitHue.rgb)+emberFlare(i.uv,aspect,_ShotLens,_ShotHue.rgb);
                    color+=flare*(1-saturate(color))*grade;
                }
                return float4(saturate(color*i.color.rgb),i.color.a);
            }
            ENDHLSL
        }
    }

 SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local __ EMBER_DESKTOP_GLOW
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _HdrEnabled;
            float _GradeStrength;
            float _VignetteStrength;
            float _BloomStrength;
            float _AbyssTone;
            float _EmberHeat;
            float _OpenArena;
            float _OpenShadowGrade, _SanityVeil;

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float3 GlowTap(float2 uv)
            {
                float2 safeUv = clamp(uv, float2(0.0, 0.0), float2(1.0, 1.0));
                float3 sampleColor = tex2D(_MainTex, safeUv).rgb;
                float peak = max(sampleColor.r, max(sampleColor.g, sampleColor.b));
                return sampleColor * smoothstep(0.72, 0.96, peak);
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 source = tex2D(_MainTex, i.uv);
                float3 color = max(source.rgb, float3(0.0, 0.0, 0.0));
                float grade = saturate(_GradeStrength);
                float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));

                // Restrained contrast and saturation retain the original artwork,
                // while separating warm ember highlights from cool abyss shadows.
                color = lerp(luminance.xxx, color, 1.0 + 0.075 * grade);
                color += (saturate(color)-0.5) * saturate(color) * (1.0-saturate(color)) * (0.25 * grade);

                float shadows = 1.0 - smoothstep(0.08, 0.58, luminance);
                float highlights = smoothstep(0.45, 0.92, luminance);
                float abyss = saturate(_AbyssTone);
                float heat = saturate(_EmberHeat);

                color += float3(-0.005, 0.002, 0.010) * shadows * abyss * grade * (1-saturate(_OpenArena));
                // Only neutral/shadow energy is reduced; saturated eyes and
                // projectile/telegraph highlights retain their original hue and power.
                float peakForShadow=max(color.r,max(color.g,color.b));
                float shadowMask=1-smoothstep(0.06,0.28,peakForShadow);
                color *= lerp(1.0, _OpenShadowGrade, shadowMask * _OpenArena);
                color += float3(0.012, 0.002, -0.007) * highlights * grade;
                color += float3(0.020, 0.002, -0.012) * highlights * heat * grade;

                // Four-tap selective glow is reserved for desktop High quality.
                // Mobile and lower presets skip every extra texture sample.
                #if defined(EMBER_DESKTOP_GLOW)
                if (_BloomStrength > 0.001)
                {
                    float2 offset = _MainTex_TexelSize.xy * 5.0;
                    float3 glow = GlowTap(i.uv + float2(offset.x, 0.0));
                    glow += GlowTap(i.uv - float2(offset.x, 0.0));
                    glow += GlowTap(i.uv + float2(0.0, offset.y));
                    glow += GlowTap(i.uv - float2(0.0, offset.y));
                    color += glow * (0.25 * _BloomStrength);
                }

                #endif

                // URP already applies its ACES transform. Only a raw FP16 input
                // gets an ACES-inspired shoulder; do not tone-map URP a second time.
                color=max(color,0.0);
                float peak=max(color.r,max(color.g,color.b));
                if(_HdrEnabled>.5) {
                    // ACES fit at the peak, preserving ember and ward hue without
                    // crushing shadow detail or changing the authored midtones.
                    float x=min(peak,64.0);
                    float aces=saturate((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14));
                    float mapped=lerp(peak,aces,smoothstep(.35,.85,peak));
                    color *= peak>0.00001?mapped/peak:1.0;
                } else {
                    // Grade additions must not clip already display-referred input.
                    float excess=max(0.0,peak-.90);
                    float mapped=peak<=.90?peak:.90+.10*excess/(excess+.10);
                    color *= peak>0.00001?mapped/peak:1.0;
                }
                float aspect = _MainTex_TexelSize.z / max(_MainTex_TexelSize.w, 1.0);
                float2 centered = (i.uv - 0.5) * float2(min(aspect, 2.4), 1.0);
                float edge = smoothstep(0.28, 0.92, dot(centered, centered));
                color *= 1.0 - edge * _VignetteStrength * grade;
                // Organic uneven peripheral shadow, no additional texture samples or camera distortion.
                float ripple=0.035*sin(centered.x*13.0+centered.y*11.0+_Time.y*1.4);
                float sanityEdge=smoothstep(.48,.95,dot(centered,centered)+ripple);
                color*=1.0-sanityEdge*saturate(_SanityVeil)*.13;

                return float4(saturate(color*i.color.rgb),i.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
