Shader "Camera2/Composite" {
	SubShader {
		Pass {
			Cull Off
			ZTest Always
			ZWrite Off
			// Blend the lower view as a RawImage would, but don't feed its alpha into bloom.
			Blend SrcAlpha OneMinusSrcAlpha, Zero Zero

			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			float4 _Rect;
			float4 _UVRect;

			struct v2f {
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
			};

			v2f vert(uint id : SV_VertexID) {
				uint index = id < 3 ? id : 6 - id;
				float2 corner = float2(index & 1, index >> 1);
				v2f o;
				o.pos = float4((_Rect.xy + corner * _Rect.zw) * 2 - 1, 0, 1);
				o.pos.y *= _ProjectionParams.x;
				o.uv = _UVRect.xy + corner * _UVRect.zw;
				return o;
			}

			half4 frag(v2f i) : SV_Target {
				return tex2D(_MainTex, i.uv);
			}
			ENDCG
		}
	}
}
