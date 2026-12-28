using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Camera2.Behaviours {
	sealed class CompositeBackground : ScriptableRenderPass {
		static readonly BaseRenderFunc<PassData, RasterGraphContext> RenderPass = Render;
		readonly List<MaterialPropertyBlock> layers = new List<MaterialPropertyBlock>();
		int count;
		Rect target;

		class PassData {
			public CompositeBackground background;
		}

		internal CompositeBackground() => renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;

		// Reuse the layer properties when dragging or resizing a viewport.
		internal void Begin(Rect rect) {
			count = 0;
			target = rect;
		}

		internal void Draw(RawImage image, Rect rect) {
			if(!rect.Overlaps(target))
				return;

			// Map desktop coordinates into the overlay's viewport. The GPU clips the excess.
			var origin = (rect.min - target.min) / target.size;
			var size = rect.size / target.size;
			var uv = image.uvRect;
			if(count == layers.Count)
				layers.Add(new MaterialPropertyBlock());
			var properties = layers[count++];
			properties.SetTexture("_MainTex", image.texture);
			properties.SetVector("_Rect", new Vector4(origin.x, origin.y, size.x, size.y));
			properties.SetVector("_UVRect", new Vector4(uv.x, uv.y, uv.width, uv.height));
		}

		public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData) {
			if(count == 0)
				return;

			using var builder = graph.AddRasterRenderPass<PassData>("Camera2 composite", out var pass);
			pass.background = this;
			builder.SetRenderAttachment(frameData.Get<UniversalResourceData>().activeColorTexture, 0, AccessFlags.ReadWrite);
			builder.SetRenderFunc(RenderPass);
		}

		static void Render(PassData pass, RasterGraphContext context) {
			var background = pass.background;
			for(int i = 0; i < background.count; i++)
				context.cmd.DrawProcedural(Matrix4x4.identity, Plugin.CompositeMaterial, 0, MeshTopology.Triangles, 6, 1, background.layers[i]);
		}
	}
}
