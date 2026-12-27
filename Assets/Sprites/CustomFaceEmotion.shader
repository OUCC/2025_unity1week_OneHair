Shader "Custom/FaceEmotionWarp"
{
    Properties
    {
        _MainTex ("Face Texture", 2D) = "white" {}
        _MaskTex ("Mask Texture (Alpha)", 2D) = "white" {}
        _EmotionTint ("Emotion Tint", Color) = (1,1,1,1)

        [Header(Outer Skin Color Blend)]
        _TargetSkinColor ("Outer Skin Color", Color) = (0.95, 0.78, 0.65, 1)
        _EdgeBlendStart ("Edge Blend Start", Range(0, 1)) = 0.60
        _EdgeBlendEnd ("Edge Blend End", Range(0, 1)) = 0.95
        _EdgeBlendPower ("Edge Blend Power", Range(0.1, 3)) = 1.0
        _PreserveLuminance ("Preserve Luminance (0=Off, 1=On)", Range(0, 1)) = 0.5

        [Header(UV Landmarks)]
        _LeftEyePos ("Left Eye UV", Vector) = (0.35, 0.60, 0, 0)
        _RightEyePos ("Right Eye UV", Vector) = (0.65, 0.60, 0, 0)
        _MouthPos ("Mouth UV", Vector) = (0.50, 0.30, 0, 0)

        [Header(Emotion Weights)]
        _WarpPower ("Warp Strength", Range(0.5, 3.0)) = 1.6
        _Anger ("Anger", Range(0,1)) = 0
        _Surprise ("Surprise", Range(0,1)) = 0
        _Sadness ("Sadness", Range(0,1)) = 0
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

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;
            fixed4 _EmotionTint;

            fixed4 _TargetSkinColor;
            float _EdgeBlendStart;
            float _EdgeBlendEnd;
            float _EdgeBlendPower;
            float _PreserveLuminance;

            float4 _LeftEyePos, _RightEyePos, _MouthPos;
            float _WarpPower;
            float _Anger, _Surprise, _Sadness;

            v2f vert (appdata_t v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target {
                float2 uv = i.uv;

                // --- 1. マスク判定（歪み前の i.uv 使用 → 外枠固定） ---
                float maskAlpha = tex2D(_MaskTex, i.uv).a;
                if (maskAlpha <= 0.01) discard;

                float p = _WarpPower;

                // --- 2. 口・顎の歪み（強化版） ---
                float2 dm = uv - _MouthPos.xy;
                float mouthMask = smoothstep(0.28, 0.0, length(dm * float2(0.85, 1.1)));

                // 怒り: 横一文字に潰し、口角を下げる
                uv.y += mouthMask * _Anger * (abs(dm.x) * 0.65 - 0.03) * p;
                // 泣き: への字口
                uv.y += mouthMask * _Sadness * (abs(dm.x) * 0.95 - 0.04) * p;
                // 驚き: 放射状へ大きく拡大（大口）
                uv -= dm * mouthMask * _Surprise * 0.55 * p;

                // --- 3. 両目・眉間の歪み（強化版） ---
                float2 dl = uv - _LeftEyePos.xy;
                float2 dr = uv - _RightEyePos.xy;
                float eyeMaskL = smoothstep(0.20, 0.0, length(dl));
                float eyeMaskR = smoothstep(0.20, 0.0, length(dr));

                // 怒り: 吊り目＋細め
                uv.y += eyeMaskL * _Anger * (dl.x * 0.85) * p;
                uv.y += eyeMaskR * _Anger * (-dr.x * 0.85) * p;
                uv.y += (eyeMaskL + eyeMaskR) * _Anger * 0.02 * p;

                // 泣き: 垂れ目＋縦に潰す
                uv.y += eyeMaskL * _Sadness * (-dl.x * 0.80) * p;
                uv.y += eyeMaskR * _Sadness * (dr.x * 0.80) * p;
                uv.y -= (eyeMaskL + eyeMaskR) * _Sadness * (abs(dl.y) * 0.15);

                // 驚き: 見開き拡大
                uv -= (eyeMaskL * dl + eyeMaskR * dr) * _Surprise * 0.45 * p;

                // --- 4. テクスチャサンプリング ---
                fixed4 texCol = tex2D(_MainTex, uv);

                // --- 5. 外周肌色補正 ---
                float2 centered = (i.uv - 0.5) * 2.0;
                float dist = length(centered);
                float edgeFactor = smoothstep(_EdgeBlendStart, _EdgeBlendEnd, dist);
                edgeFactor = pow(saturate(edgeFactor), _EdgeBlendPower);

                float lum = dot(texCol.rgb, float3(0.299, 0.587, 0.114));
                fixed3 targetRGB = lerp(_TargetSkinColor.rgb, _TargetSkinColor.rgb * (lum * 1.4), _PreserveLuminance);
                texCol.rgb = lerp(texCol.rgb, targetRGB, edgeFactor);

                // --- 6. 感情Tint・最終アルファ ---
                fixed4 col = texCol * _EmotionTint * i.color;
                col.a = texCol.a * maskAlpha * _EmotionTint.a * i.color.a;

                return col;
            }
            ENDCG
        }
    }
}
