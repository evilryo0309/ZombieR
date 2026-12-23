// Everything in the yard. The player's lamp sits at the eye, so nothing the player sees needs a shadow.
// The light falls in flat steps, to match the flat shapes of the dial.
Shader "ZombieR/Torch"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        // The faces are flat and thin, and some are seen from behind.
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // Head and arms lean with the body round the hip. A limb is pitch and roll. See Limbs.cs.
            float4 _Limbs[7];
            float4 _Hip;
            // How much the thing shines white, just after a shot met it.
            float _Blink;

            float3 _LampWay;
            // Cosine of the edge, cosine of the full light, metres of reach, strength.
            float4 _LampBeam;
            float4 _LampInk;
            float4 _SkyInk;
            float4 _FogInk;
            float4 _FlashInk;
            // A lamp on the ground: where, and how strong.
            float4 _Glimmer;
            float4 _GlimmerInk;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float4 traits : TEXCOORD0;
                float3 joint : TEXCOORD1;
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 traits : TEXCOORD2;
            };

            float3 turned(float3 p, float pitch, float roll)
            {
                float s, c;
                sincos(roll, s, c);
                p = float3(p.x * c - p.y * s, p.x * s + p.y * c, p.z);
                sincos(pitch, s, c);
                return float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
            }

            v2f vert(appdata v)
            {
                int limb = (int)(v.traits.x + 0.5);
                float4 pose = _Limbs[limb];
                float3 at = turned(v.vertex.xyz - v.joint, pose.x, pose.y) * (1 - pose.w) + v.joint;
                float3 normal = turned(v.normal, pose.x, pose.y);
                // Limbs 4 and 5 are the legs. The rest hangs on the body.
                if (limb != 0 && limb != 4 && limb != 5)
                {
                    at = turned(at - _Hip.xyz, _Limbs[0].x, _Limbs[0].y) + _Hip.xyz;
                    normal = turned(normal, _Limbs[0].x, _Limbs[0].y);
                }

                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz;
                o.position = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = mul((float3x3)unity_ObjectToWorld, normal);
                o.color = v.color;
                o.traits = v.traits.yz;
                return o;
            }

            // Flat steps with a soft edge one pixel wide.
            float stepped(float light)
            {
                const float steps = 5;
                float scaled = light * steps, whole = floor(scaled), edge = max(fwidth(scaled), 1e-4);
                return (whole + smoothstep(1 - min(edge, 1), 1, scaled - whole)) / steps;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 toEye = _WorldSpaceCameraPos - i.world;
                float far = length(toEye);
                float3 way = toEye / far;
                float3 normal = normalize(i.normal);
                float facing = abs(dot(normal, way));
                float glow = i.traits.x, clear = i.traits.y;

                float cone = smoothstep(_LampBeam.x, _LampBeam.y, dot(-way, _LampWay));
                float reach = 1 / (1 + pow(far / _LampBeam.z, 3));
                float beam = stepped(saturate(cone * reach * lerp(0.5, 1, facing) * _LampBeam.w));

                float3 toGlimmer = _Glimmer.xyz - i.world;
                float glimmer = stepped(saturate(_Glimmer.w / (1 + dot(toGlimmer, toGlimmer) * 0.35)));

                float sky = 0.6 + 0.4 * abs(normal.y);
                float3 light = _SkyInk.rgb * sky + _LampInk.rgb * beam + _GlimmerInk.rgb * glimmer + _FlashInk.rgb * _FlashInk.a / (1 + far * far * 0.02);

                float seen = lerp(exp(-far * far * 0.0016), 1, clear);
                float3 ink = lerp(_FogInk.rgb, i.color.rgb * light, seen);
                ink = lerp(ink, i.color.rgb, glow * lerp(1, seen, 0.55));
                ink = lerp(ink, float3(0.97, 0.95, 0.92), _Blink);
                return fixed4(ink, 1);
            }
            ENDCG
        }
    }
}
