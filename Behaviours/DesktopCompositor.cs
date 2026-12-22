using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Camera2.Behaviours {
	sealed class DesktopCompositor : IDisposable {
		readonly CommandBuffer commands = new CommandBuffer { name = "Camera2 desktop" };
		readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
		readonly Material material = new Material(Shader.Find("UI/Default"));
		readonly Mesh quad = new Mesh {
			vertices = new[] { Vector3.zero, Vector3.up, Vector3.up + Vector3.right, Vector3.right },
			uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
			colors = new[] { Color.white, Color.white, Color.white, Color.white },
			triangles = new[] { 0, 1, 2, 0, 2, 3 }
		};

		public void Begin() {
			commands.Clear();
			commands.SetViewport(new Rect(0, 0, Screen.width, Screen.height));
#if !DEBUG
			commands.ClearRenderTarget(false, true, Color.black);
#endif
			commands.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0, 1, 0, 1, -1, 1));
		}

		public void Draw(RenderTexture texture, Rect rect) {
			var scale = new Vector3(rect.width, rect.height, 1);
			var matrix = Matrix4x4.TRS(rect.position, Quaternion.identity, scale);
			properties.SetTexture("_MainTex", texture);
			commands.DrawMesh(quad, matrix, material, 0, 0, properties);
		}

		public void Present() {
			// The camera shader outputs linear color. Restore Unity's state for subsequent overlays.
			var previous = RenderTexture.active;
			var previousSRGB = GL.sRGBWrite;
			RenderTexture.active = null;
			GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
			Graphics.ExecuteCommandBuffer(commands);
			RenderTexture.active = previous;
			GL.sRGBWrite = previousSRGB;
		}

		public void Dispose() {
			commands.Release();
			UnityEngine.Object.Destroy(quad);
			UnityEngine.Object.Destroy(material);
		}
	}
}
