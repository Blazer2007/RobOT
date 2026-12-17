// Realce do objeto em foco (o que o E vai usar): brilho nas bordas (fresnel) a pulsar, aditivo.
// É acrescentado como material extra ao objeto só enquanto está em foco (InteractHighlighter),
// por isso funciona em qualquer objeto sem mexer nos materiais dele.
Shader "RobOT/InteractHighlight"
{
    Properties
    {
        _Color ("Cor", Color) = (0.3, 0.9, 1, 1)
        _RimPower ("Largura da borda (maior = mais fina)", Range(0.5, 8)) = 2.5
        _PulseSpeed ("Velocidade do pulso", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Highlight"
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _RimPower;
                half _PulseSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.viewWS = GetWorldSpaceViewDir(p.positionWS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half rim = pow(1.0h - saturate(dot(normalize(i.normalWS), normalize(i.viewWS))), _RimPower);
                half pulse = lerp(0.5h, 1.0h, 0.5h + 0.5h * sin(_Time.y * _PulseSpeed));
                return half4(_Color.rgb * rim * pulse, 1.0h);
            }
            ENDHLSL
        }
    }
}
