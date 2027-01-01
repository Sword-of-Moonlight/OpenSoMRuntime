Shader "OpenSoM/Sprites/Sprite (Texture, Colour, Colour Key)"
{
    Properties
    {
        [MainTexture] _MainTex("Texture", 2D) = "white" {}
        [MainColor]   _BaseColor("Tint", Color) = (1, 1, 1, 1)

        _ColourKey("Colour Key (RGB = Key, A = Threshold)", Color) = (0, 0, 0, 0.001)

        [Header(Blend State)]
        [Enum(UnityEngine.Rendering.BlendMode)] _BlendColourSrc("Blend Colour Source", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _BlendColourDst("Blend Colour Destination", Float) = 10
        [Enum(UnityEngine.Rendering.BlendMode)] _BlendAlphaSrc("Blend Alpha Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _BlendAlphaDst("Blend Alpha Destination", Float) = 10
        [Enum(UnityEngine.Rendering.BlendOp)] _BlendOperation("Blend Operation", Float) = 0

        [Header(Culling and Z Buffer)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 0

        [Enum(Off, 0, On, 1)] _ZWrite("Depth Write (ZWrite)", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth Test (ZTest)", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType"      = "Transparent"
            "Queue"           = "Transparent"
            "RenderPipeline"  = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            /**
             * Render State
            **/
            Blend[_BlendColourSrc][_BlendColourDst],[_BlendAlphaSrc][_BlendAlphaDst]
            BlendOp[_BlendOperation]
            ZWrite[_ZWrite]
            ZTest[_ZTest]
            Cull[_Cull]

            HLSLPROGRAM
            #pragma vertex PassthroughVertex
            #pragma fragment PassthroughFragment

            /**
             * Include
            **/
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            /**
             * Program -> Vertex
            **/
            struct p2v
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
                float4 colour : COLOR;
            };

            /**
             * Vertex -> Fragment
            **/
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
                float4 colour : COLOR;
            };

            /**
             * Fragment -> Screen
            **/
            struct f2s
            {
                float4 colour : SV_Target;
            };

            /**
             * Samplers & Parameters
            **/
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ColourKey;

                float4 _MainTex_ST;
                half4 _BaseColor;
            CBUFFER_END

            //
            // Vertex Shader
            //
            v2f PassthroughVertex(p2v IN)
            {
                // Create output structure
                v2f OUT;

                // Prepare data for fragment
                OUT.vertex = TransformObjectToHClip(IN.vertex.xyz);
                OUT.uv     = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.colour = IN.colour;

                return OUT;
            }

            //
            // Fragment Shader
            //
            f2s PassthroughFragment(v2f IN)
            {
                // Create output structure
                f2s OUT;

                // Sample base texture
                float4 C = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);

                // We will apply colour key clipping based on the raw texture value only - A needs scaling because of unity conversions...
                clip(distance(C.rgb, _ColourKey.rgb) - (_ColourKey.a * 1.7320508));

                // Final colour calculation
                OUT.colour = (C * _BaseColor) * IN.colour;

                return OUT;
            }
            ENDHLSL
        }
    }
}
