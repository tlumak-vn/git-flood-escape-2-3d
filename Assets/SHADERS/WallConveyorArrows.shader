// URP unlit shader for conveyor / sticky walls.
// Arrows are drawn in WORLD space, so they always run in the world direction set by the
// wall script, look identical from both sides of the wall, and ignore the cube's UVs / Scale.
// Arrows appear ONLY on the two big faces (normal along _FaceAxisLocal); all other faces
// show the plain base color.
// The tile may have ANY aspect ratio: tile height = _ArrowTileSize world units, tile width
// follows the picture proportions (read from _ArrowTex_TexelSize), so arrows are never stretched.
// NOTE: ASCII only on purpose (safer for the shader compiler).
Shader "Custom/WallConveyorArrows"
{
    Properties
    {
        _BaseColor ("Base Color (wall + faces without arrows)", Color) = (0.15, 0.15, 0.18, 1)
        _ArrowTex ("Arrow Tile (PNG with alpha, arrow points UP)", 2D) = "white" {}
        _ArrowColor ("Arrow Color (tint)", Color) = (1, 1, 1, 1)
        _ArrowOpacity ("Arrow Opacity", Range(0, 1)) = 1
        _ArrowTileSize ("Tile Height (world units) - set by script", Float) = 1
        _ArrowSpeed ("Arrow Speed (units/sec) - set by script", Float) = 2
        _MoveDirLocal ("Move Direction (local) - set by script", Vector) = (0, 1, 0, 0)
        _FaceAxisLocal ("Big Face Axis (local) - set by script", Vector) = (0, 0, 1, 0)
        _ArrowFaceThreshold ("Face Match Threshold", Range(0.5, 1)) = 0.9
        _ArrowOffsetX ("Horizontal Offset (world units) - set by script", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ArrowTex);
            SAMPLER(sampler_ArrowTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ArrowTex_ST;
                float4 _ArrowTex_TexelSize;
                half4 _BaseColor;
                half4 _ArrowColor;
                half _ArrowOpacity;
                float _ArrowTileSize;
                float _ArrowSpeed;
                float4 _MoveDirLocal;
                float4 _FaceAxisLocal;
                half _ArrowFaceThreshold;
                float _ArrowOffsetX;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 color = _BaseColor.rgb;

                float3 n = normalize(IN.normalWS);

                // Is this one of the two big faces? (normal parallel to the big-face axis)
                float3 face_axis_ws = TransformObjectToWorldDir(_FaceAxisLocal.xyz);
                float on_arrow_face = step(_ArrowFaceThreshold, abs(dot(n, face_axis_ws)));

                // World movement direction (follows wall rotation automatically).
                float3 dir = TransformObjectToWorldDir(_MoveDirLocal.xyz);

                // Axis across the face. Sign follows the face normal, so the tile looks the
                // same from both sides of the wall (keep the arrow left-right symmetric).
                float3 side = cross(n, dir);
                side = side / max(length(side), 0.0001);

                // Tile proportions (width / height of the picture). Falls back to 1 if unknown.
                float aspect = (_ArrowTex_TexelSize.w > 0.5) ? (_ArrowTex_TexelSize.z / _ArrowTex_TexelSize.w) : 1.0;

                float tile_h = max(_ArrowTileSize, 0.01);
                float tile_w = tile_h * aspect;

                // The pattern is anchored to the WALL (its pivot), not to the world origin:
                // with offset 0 the tile is centered on the wall, whatever its world position.
                float3 origin_ws = mul(UNITY_MATRIX_M, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                float3 rel = IN.positionWS - origin_ws;

                float2 uv;
                uv.x = (dot(rel, side) - _ArrowOffsetX) / tile_w + 0.5;
                // Pattern slides toward +dir over time -> arrows run in the movement direction.
                uv.y = (dot(rel, dir) - _ArrowSpeed * _Time.y) / tile_h;

                half4 arrow = SAMPLE_TEXTURE2D(_ArrowTex, sampler_ArrowTex, uv);

                // Mask = alpha channel of the PNG; arrow color = tile color * tint.
                half a = arrow.a * _ArrowOpacity * on_arrow_face;
                color = lerp(color, _ArrowColor.rgb * arrow.rgb, a);

                return half4(color, 1);
            }
            ENDHLSL
        }

        // Shadows and depth are borrowed from URP Lit so the wall still casts shadows.
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }

    FallBack Off
}
