Shader "UI/Ember HDR Present" {
    Properties { [PerRendererData] _MainTex ("Scene", 2D)="white" {} }
    SubShader {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            sampler2D _MainTex;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; return o; }
            float4 frag(v2f i) : SV_Target {
                float4 source=tex2D(_MainTex,i.uv);
                float3 color=max(source.rgb,0.0);
                float peak=max(color.r,max(color.g,color.b));
                // Compress highlights smoothly while leaving dark and midtone values intact.
                float extra=max(0.0,peak-0.82);
                float mapped=peak<=0.82?peak:0.82+0.18*extra/(extra+0.18);
                color *= peak>0.00001?mapped/peak:1.0;
                return float4(saturate(color*i.color.rgb),i.color.a);
            }
            ENDCG
        }
    }
}
