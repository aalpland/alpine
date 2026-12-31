Shader "AlpineSki/SnowTess"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (0.9,0.93,0.97,1)
        _Tess ("Tessellation", Range(1,16)) = 6
        _Displace ("Kabartı (m)", Range(0,0.05)) = 0.02
        _Scatter ("Işık saçılması", Color) = (0.35,0.55,0.8,1)
        _Sparkle ("Parıltı", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.6
            #pragma vertex vert
            #pragma hull hull
            #pragma domain domain
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Scatter;
                float _Tess, _Displace, _Sparkle;
            CBUFFER_END

            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct C { float3 p : INTERNALTESSPOS; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; };
            struct F { float e[3] : SV_TessFactor; float i : SV_InsideTessFactor; };

            C vert(A a) { C o; o.p = TransformObjectToWorld(a.p.xyz); o.n = TransformObjectToWorldNormal(a.n); return o; }

            // Kenar bazlı mesafe: komşu üçgenler arasında çatlak oluşmaz.
            float Factor(float3 a, float3 b)
            {
                float d = distance((a + b) * 0.5, _WorldSpaceCameraPos);
                return lerp(_Tess, 1, saturate((d - 6) / 30));
            }
            F patch(InputPatch<C,3> p)
            {
                F f;
                f.e[0] = Factor(p[1].p, p[2].p);
                f.e[1] = Factor(p[2].p, p[0].p);
                f.e[2] = Factor(p[0].p, p[1].p);
                f.i = (f.e[0] + f.e[1] + f.e[2]) / 3;
                return f;
            }
            [domain("tri")] [outputcontrolpoints(3)] [outputtopology("triangle_cw")]
            [partitioning("fractional_odd")] [patchconstantfunc("patch")]
            C hull(InputPatch<C,3> p, uint id : SV_OutputControlPointID) { return p[id]; }

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                            lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            [domain("tri")]
            V domain(F f, const OutputPatch<C,3> p, float3 b : SV_DomainLocation)
            {
                V o;
                o.ws = p[0].p * b.x + p[1].p * b.y + p[2].p * b.z;
                o.n = p[0].n * b.x + p[1].n * b.y + p[2].n * b.z;
                o.ws.y += Noise(o.ws.xz * 2.5) * _Displace;
                o.cs = TransformWorldToHClip(o.ws);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                // İnce kar dokusu için normal bozulması
                n = normalize(n + float3(Noise(i.ws.xz * 9) - 0.5, 0, Noise(i.ws.zx * 9) - 0.5) * 0.15);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float wrap = saturate((dot(n, l.direction) + 0.3) / 1.3);
                float3 col = _BaseColor.rgb * (SampleSH(n) + l.color * wrap * l.shadowAttenuation * 0.8);
                // Sahte subsurface scattering: güneşe karşı bakışta ve gölgede mavimsi ışık
                col += _Scatter.rgb * (pow(saturate(dot(view, -l.direction)), 4) * 0.35 + (1 - l.shadowAttenuation) * 0.08);
                float spec = pow(saturate(dot(n, normalize(l.direction + view))), 24);
                col += step(0.992, Hash(floor(i.ws.xz * 40) + floor(view.xz * 12))) * spec * _Sparkle * 3 * l.shadowAttenuation;
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    // Mobil / tessellation desteklemeyen GPU'lar için aynı görünümde hafif SubShader.
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _Scatter;
                float _Tess, _Displace, _Sparkle;
            CBUFFER_END

            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; };

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                            lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }

            V vert(A a)
            {
                V o;
                o.ws = TransformObjectToWorld(a.p.xyz);
                o.n = TransformObjectToWorldNormal(a.n);
                o.cs = TransformWorldToHClip(o.ws);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                n = normalize(n + float3(Noise(i.ws.xz * 9) - 0.5, 0, Noise(i.ws.zx * 9) - 0.5) * 0.15);
                float3 view = normalize(_WorldSpaceCameraPos - i.ws);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float wrap = saturate((dot(n, l.direction) + 0.3) / 1.3);
                float3 col = _BaseColor.rgb * (SampleSH(n) + l.color * wrap * l.shadowAttenuation * 0.8);
                col += _Scatter.rgb * (pow(saturate(dot(view, -l.direction)), 4) * 0.35 + (1 - l.shadowAttenuation) * 0.08);
                float spec = pow(saturate(dot(n, normalize(l.direction + view))), 24);
                col += step(0.992, Hash(floor(i.ws.xz * 40) + floor(view.xz * 12))) * spec * _Sparkle * 3 * l.shadowAttenuation;
                return half4(MixFog(col, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    Fallback "Universal Render Pipeline/Lit"
}
