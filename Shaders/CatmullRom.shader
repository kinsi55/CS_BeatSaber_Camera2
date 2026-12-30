Shader "Camera2/CatmullRom" {
	Properties {
		[PerRendererData] _MainTex ("Texture", 2D) = "white" {}
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" }
		Pass {
			Cull Off
			ZWrite Off
			ZTest Always
			Blend SrcAlpha OneMinusSrcAlpha

			CGPROGRAM
			#pragma vertex vert_img
			#pragma fragment frag
			#pragma target 4.0
			#include "UnityCG.cginc"

			sampler2D _MainTex;
			float4 _MainTex_TexelSize;

			float4 frag(v2f_img i) : SV_Target {
				float2 pixel = i.uv * _MainTex_TexelSize.zw;
				float2 basePixel = floor(pixel - 0.5) + 0.5;
				float2 f = pixel - basePixel;

				// Combine the two positive inner weights with bilinear sampling on each axis.
				float2 left = -0.5 * f * (1 - f) * (1 - f);
				float2 right = -0.5 * f * f * (1 - f);
				float2 middle = 1 - left - right;
				float2 offset = f * (0.5 + f * (2 - 1.5 * f)) / middle;
				float2 pos[3] = { basePixel - 1, basePixel + offset, basePixel + 2 };
				float2 weight[3] = { left, middle, right };

				float4 color = 0;
				[unroll] for(int y = 0; y < 3; y++)
					[unroll] for(int x = 0; x < 3; x++) {
						float2 uv = float2(pos[x].x, pos[y].y) * _MainTex_TexelSize.xy;
						color += tex2Dlod(_MainTex, float4(uv, 0, 0)) * weight[x].x * weight[y].y;
					}
				return saturate(color);
			}
			ENDCG
		}
	}
}
