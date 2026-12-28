Shader "UI/EndingEarthBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Earth background", 2D) = "black" {}
        _Crop ("Aspect crop", Vector) = (1,1,0,0)
        _Zoom ("Zoom", Float) = 1
        _Offset ("Offset", Vector) = (0,0,0,0)
        _Grade ("Grade", Range(0,1)) = 0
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
            sampler2D _MainTex;
            float _Zoom, _Grade;
            float4 _Crop, _Offset, _ClipRect;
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
                float2 uv = ((i.uv - .5) / max(1, _Zoom) + _Offset.xy) * _Crop.xy + .5;
                fixed4 col = tex2D(_MainTex, saturate(uv));
                col.rgb *= lerp(float3(1,1,1), float3(.94,.98,1.02), _Grade);
                col *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
