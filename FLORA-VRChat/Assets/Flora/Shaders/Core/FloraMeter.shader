Shader "Hidden/Flora/Meter"
{
    Properties { _MainTex("Envelope",2D)="black"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i):SV_Target
            {
                float v=tex2D(_MainTex,i.uv).r;
                float level=step(i.uv.y,v)*step(.055,frac(i.uv.x*12));
                return fixed4((.055+.8*level).xxx,1);
            }
            ENDCG
        }
    }
}
