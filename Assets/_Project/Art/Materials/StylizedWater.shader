// Gölet için basit, çizgi film tarzı su yüzeyi: yavaşça dalgalanır, güneş ışığında parıldar,
// kenarlara doğru yumuşakça kaybolur (quad'ı elips şeklinde gösterir). Saydamdır, alttaki modelin
// suyu hafifçe görünür. Bir Quad'a ver, Quad'ı göletin suyunun hemen üstüne yatır.
Shader "HarvestGrid/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Kenar Rengi", Color) = (0.55, 0.85, 0.95, 0.55)
        _DeepColor ("Orta Rengi", Color) = (0.25, 0.6, 0.85, 0.8)
        _EdgeSoftness ("Kenar Yumuşaklığı", Range(0.01, 0.6)) = 0.25
        _RippleScale ("Dalga Sıklığı", Float) = 3
        _RippleSpeed ("Dalga Hızı", Float) = 0.4
        _RippleStrength ("Dalga Gücü", Range(0, 1)) = 0.35
        _Sparkle ("Parıltı", Range(0, 3)) = 1.2
        _SparkleSharpness ("Parıltı Keskinliği", Range(8, 256)) = 90
        _LineAmount ("Açık Çizgiler", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor;
                half _EdgeSoftness, _RippleScale, _RippleSpeed, _RippleStrength;
                half _Sparkle, _SparkleSharpness, _LineAmount;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes a)
            {
                Varyings o;
                VertexPositionInputs vp = GetVertexPositionInputs(a.positionOS.xyz);
                o.positionCS = vp.positionCS;
                o.positionWS = vp.positionWS;
                o.uv = a.uv;
                o.fogFactor = ComputeFogFactor(vp.positionCS.z);
                return o;
            }

            // Dalga yüksekliği: iki farklı yönde kayan sinüs deseni
            float Wave(float2 p, float t)
            {
                float w = sin(p.x * 1.7 + t * 1.3) * cos(p.y * 1.3 - t);
                w += 0.5 * sin((p.x + p.y) * 2.9 - t * 1.7);
                w += 0.25 * sin((p.x - p.y) * 5.1 + t * 2.3);
                return w;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Quad'ı elipse çevir: merkezden uzaklaştıkça saydamlaş
                float r = length(i.uv - 0.5) * 2.0;
                float mask = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, r);
                if (mask <= 0.001) discard;

                float t = _Time.y * _RippleSpeed * 3.0;
                float2 p = i.positionWS.xz * _RippleScale;
                float e = 0.05;
                float h  = Wave(p, t);
                float hx = Wave(p + float2(e, 0), t);
                float hz = Wave(p + float2(0, e), t);
                float3 n = normalize(float3(-(hx - h) / e * _RippleStrength * 0.15, 1.0, -(hz - h) / e * _RippleStrength * 0.15));

                // Renk: kenarlar açık ve saydam, ortası koyu
                half4 col = lerp(_DeepColor, _ShallowColor, smoothstep(0.2, 1.0, r));

                // Güneşte parıltı
                Light light = GetMainLight();
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 halfDir = normalize(light.direction + viewDir);
                float spec = pow(saturate(dot(n, halfDir)), _SparkleSharpness) * _Sparkle;

                // Çizgi film suyu gibi ince açık çizgiler
                float lines = smoothstep(0.75, 0.95, frac(h * 0.6 + 0.5)) * _LineAmount * (1.0 - r * 0.5);

                half3 rgb = col.rgb * (0.75 + 0.25 * light.color) + (spec + lines) * light.color;
                rgb = MixFog(rgb, i.fogFactor);
                return half4(rgb, saturate(col.a + spec * 0.5 + lines) * mask);
            }
            ENDHLSL
        }
    }
}
