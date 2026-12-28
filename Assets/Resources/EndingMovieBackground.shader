Shader "UI/EndingMovieBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Movie", 2D) = "black" {}
        _SpaceTex ("Space", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; fixed4 color : COLOR; };
            sampler2D _MainTex, _SpaceTex;
            float4 _ClipRect;
            v2f vert(appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 scene = tex2D(_MainTex, i.uv).rgb;
                fixed3 space = tex2D(_SpaceTex, i.uv).rgb;
                // 本編の金髪が背景側に重複しないよう星空で補う。
                float gold = smoothstep(.10, .30, scene.r - scene.b)
                           * smoothstep(.035, .16, scene.g - scene.b);
                fixed4 col = fixed4(lerp(scene, space, gold), 1) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
