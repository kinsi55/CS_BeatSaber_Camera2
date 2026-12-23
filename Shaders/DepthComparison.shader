Shader "Camera2/DepthComparison" {
	SubShader {
		Pass {
			Cull Off ZWrite Off ZTest Always
			CGPROGRAM
			#pragma vertex vert_img
			#pragma fragment frag
			#pragma target 4.5
			#pragma multi_compile_local __ CAM2_DEPTH_MS
			#include "UnityCG.cginc"

			UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
			#include "SceneDepth.cginc"
			int _Mode;

			// Scale by distance in metres so a long far clip doesn't wash out nearby detail.
			float shade(float raw) {
				#if defined(UNITY_REVERSED_Z)
					float depth = 1 - raw;
				#else
					float depth = raw;
				#endif
				if(depth >= 1) return 0;
				float metres = unity_OrthoParams.w ? lerp(_ProjectionParams.y, _ProjectionParams.z, depth) : LinearEyeDepth(raw);
				return 1 / (1 + metres * 0.2);
			}

			fixed4 frag(v2f_img i) : SV_Target {
				float a = shade(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv));
				float b = shade(nearestSceneDepth(i.pos.xy));
				if(_Mode == 1) return fixed4(a, a, a, 1);
				if(_Mode == 2) return fixed4(b, b, b, 1);
				if(b > a + 0.001) return fixed4(0, 1, 0, 1);
				if(a > b + 0.001) return fixed4(1, 0, 1, 1);
				return fixed4(a * 0.25, a * 0.25, a * 0.25, 1);
			}
			ENDCG
		}
	}
}
