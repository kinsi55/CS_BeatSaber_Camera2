using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Camera2.Behaviours {
	// Record only when the layout changes. The textures themselves update every frame.
	sealed class CompositeBackground {
		const CameraEvent Stage = CameraEvent.BeforeForwardOpaque;
		readonly Camera camera;
		readonly CommandBuffer commands = new CommandBuffer { name = "Camera2 composite" };
		readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
		Rect target;

		internal CompositeBackground(Camera camera) {
			this.camera = camera;
			camera.AddCommandBuffer(Stage, commands);
		}

		internal void Begin(Rect rect) {
			commands.Clear();
			target = rect;
		}

		internal void Draw(RawImage image, Rect rect) {
			if(!rect.Overlaps(target))
				return;

			// Map desktop coordinates into the overlay's viewport. The GPU clips the excess.
			var origin = (rect.min - target.min) / target.size;
			var size = rect.size / target.size;
			var uv = image.uvRect;
			properties.SetTexture("_MainTex", image.texture);
			properties.SetVector("_Rect", new Vector4(origin.x, origin.y, size.x, size.y));
			properties.SetVector("_UVRect", new Vector4(uv.x, uv.y, uv.width, uv.height));
			commands.DrawProcedural(Matrix4x4.identity, Plugin.CompositeMaterial, 0, MeshTopology.Triangles, 6, 1, properties);
		}

		internal void Dispose() {
			if(camera)
				camera.RemoveCommandBuffer(Stage, commands);
			commands.Release();
		}
	}
}
