// Flat color from the vertices. A font's texture carries only opacity, and no texture means solid.
Shader "Kit/Paint"
{
    Properties { _MainTex ("Opacity", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest Always
        // The second pair keeps the canvas itself opaque, or the page would shine through.
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct v2f
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION, fixed4 color : COLOR, float2 uv : TEXCOORD0)
            {
                v2f o;
                // Graphics.DrawMeshNow brings back the view of the camera, and the paint lies on the glass in front of it.
                o.position = mul(UNITY_MATRIX_P, float4(vertex.xyz, 1));
                o.color = color;
                o.uv = uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(i.color.rgb, i.color.a * tex2D(_MainTex, i.uv).a);
            }
            ENDCG
        }
    }
}
