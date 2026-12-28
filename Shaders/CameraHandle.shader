Shader "Camera2/Handle" {
	Properties {
		_Color ("Tint", Color) = (1,1,1,1)
		_ZTest ("Depth test", Float) = 4
		_ZWrite ("Depth write", Float) = 1
	}
	SubShader {
		Pass {
			Tags { "LightMode"="SRPDefaultUnlit" }
			ZTest [_ZTest]
			ZWrite [_ZWrite]
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			fixed4 _Color;
			struct v2f {
				float4 vertex : SV_POSITION;
				fixed3 color : COLOR;
				UNITY_VERTEX_OUTPUT_STEREO
			};

			v2f vert(appdata_full v) {
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_OUTPUT(v2f, o);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.vertex = UnityObjectToClipPos(v.vertex);
				// Fixed studio lighting keeps the handle readable on dark maps.
				float light = 0.77 + 0.23 * dot(v.normal, float3(-0.6, 0.8, 0));
				o.color = v.color.rgb * light;
				#ifndef UNITY_COLORSPACE_GAMMA
					o.color = GammaToLinearSpace(o.color);
				#endif
				o.color *= _Color.rgb;
				return o;
			}

			fixed4 frag(v2f i) : SV_Target {
				// Beat Saber uses alpha for bloom. Blending is off, so the body stays opaque.
				return fixed4(i.color, 0);
			}
			ENDCG
		}
	}
}
