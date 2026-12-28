Shader "UI/EndingFaceOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Face", 2D) = "white" {}
        _Emotion ("Anger, surprise, sadness", Vector) = (0,0,0,0)
        _Opacity ("Opacity", Range(0,1)) = 1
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
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float4 _Emotion;
            float _Opacity;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float2 dl = p - float2(.35,.60);
                float2 dr = p - float2(.65,.60);
                float2 dm = p - float2(.5,.30);
                float l = 1 - smoothstep(0,.22,length(dl));
                float r = 1 - smoothstep(0,.22,length(dr));
                float m = 1 - smoothstep(0,.30,length(dm));
                float2 uv = p;
                uv.y += _Emotion.x * (l * dl.x - r * dr.x) * .9;
                uv.y += _Emotion.z * m * (abs(dm.x) - .04) * .9;
                uv -= _Emotion.y * (l * dl + r * dr + m * dm) * .45;
                fixed4 col = tex2D(_MainTex, saturate(uv));
                // 写真の四隅を表示せず、輪郭を映像へなじませる。
                float2 q = (p - .5) * 2;
                float mask = 1 - smoothstep(.72, 1, length(q));
                col.rgb *= lerp(float3(1,1,1), float3(1,.78,.72), _Emotion.x * .35);
                col.rgb *= lerp(float3(1,1,1), float3(.78,.88,1), _Emotion.z * .3);
                col.a *= mask * _Opacity;
                return col * i.color;
            }
            ENDCG
        }
    }
}
