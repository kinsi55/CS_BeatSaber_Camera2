Shader "Unlit/LuminanceKey" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Threshold ("Color Threshold", Range(0.0,79.5)) = 30.0
	}
	SubShader {
		Tags { "Queue"="Overlay" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" }

		Blend Off

		Pass {
			ZClip False
			Cull Off
			ZTest Always
			ZWrite Off

			CGPROGRAM

			#pragma vertex vert_img
			#pragma fragment frag
			#pragma target 4.5
			#pragma multi_compile_local __ CAM2_DEPTH_MS

			#include "UnityCG.cginc"

			sampler2D_half _CameraDepthTexture;
			sampler2D_half _MainTex;
			half _Threshold;
			half _DepthInput; // 0 = none, 1 = rendered depth, 2 = scene coverage
			half _DepthOnly;
			#include "SceneDepth.cginc"

			fixed4 frag (v2f_img i) : SV_Target {
				fixed4 col = tex2D(_MainTex, i.uv);

				if(_DepthInput == 0) {
					col.a = 1;
					return col;
				}

				// Input alpha carries bloom, not coverage.
				float intensity = max(col.r, max(col.g, col.b));
				float key = intensity * (80 - _Threshold);
				float alpha = _DepthOnly ? 0 : saturate(key * key);

				if(_DepthInput == 2) {
					alpha = max(alpha, sceneCoverage(i.pos.xy));
				} else {
					float d = tex2D(_CameraDepthTexture, i.uv).r;
					float depthAlpha = saturate((1 - Linear01Depth(d)) * 40);
					alpha = max(alpha, depthAlpha);
				}

				col.a = alpha;
				return col;
			}
			ENDCG
		}
	}
}
