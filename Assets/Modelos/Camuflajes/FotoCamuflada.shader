// El camuflaje sobre la foto del arma en los menús. La foto trae también la sombra que el arma deja en el cuerpo: esa no se toca.
Shader "LightWars/FotoCamuflada"
{
    Properties
    {
        [PerRendererData] _MainTex("Foto", 2D) = "white" {}
        [NoScaleOffset] _Patron("Dibujo", 2D) = "black" {}
        _Metros("Lo que mide el dibujo", Float) = 0.2
        _Fuerza("Cuánto resalta", Float) = 1
        _Luz("Luz propia", Vector) = (0, 0, 0, 0)
        _Late("Cuánto late", Range(0, 1)) = 0
        // Lo que abarca la foto en metros (PrepararSoldado.cs), y el coseno y el seno del giro del arma en ella.
        _Foto("Foto", Vector) = (1.296, 2.26, 0.922, -0.386)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "UnityCG.cginc"

            sampler2D _MainTex, _Patron;
            half4 _Luz;
            float4 _Foto;
            half _Fuerza, _Late;
            float _Metros;

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 enArma : TEXCOORD1;
            };

            Salida Vertice(float4 posicion : POSITION, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Salida s;
                s.posicion = UnityObjectToClipPos(posicion);
                s.color = color;
                s.uv = uv;
                float2 metros = (uv - 0.5) * _Foto.xy;
                s.enArma = float2(metros.x * _Foto.z + metros.y * _Foto.w, metros.y * _Foto.z - metros.x * _Foto.w);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                // Con el color puesto antes, lo apagado se ve apagado también con el dibujo encima.
                half4 foto = tex2D(_MainTex, s.uv) * s.color;
                half4 dibujo = tex2D(_Patron, s.enArma / _Metros);
                half claro = dot(foto.rgb, half3(0.3, 0.59, 0.11));
                half pulso = 1.0 + _Late * sin(_Time.y * 2.4 - s.enArma.x * 11.0) * 0.6;
                half3 pintado = dibujo.rgb * ((0.3 + 1.5 * claro) * _Fuerza + dibujo.a * _Luz.y * pulso * 0.6 + _Luz.x) + claro * claro * 0.35;
                foto.rgb = lerp(foto.rgb, saturate(pintado), smoothstep(0.82, 0.98, foto.a));
                return foto;
            }
            ENDHLSL
        }
    }
}
