using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Camera2.Behaviours {
	sealed class SpoutSender : IDisposable {
		// Relative to Beat Saber_Data/Plugins/x86_64 so Unity calls UnityPluginLoad.
		const string Library = "../../../Libs/Native/KlakSpout";
		[DllImport(Library)] static extern IntPtr GetRenderEventCallback();
		[DllImport(Library)] static extern IntPtr CreateSender(string name, int width, int height);

		// KlakSpout Plugin/Event.h
		const int UpdateSender = 0, CloseSender = 2;
		static readonly IntPtr callback;
		internal static bool available => callback != IntPtr.Zero;

		static SpoutSender() {
			var api = SystemInfo.graphicsDeviceType;
			if(api != GraphicsDeviceType.Direct3D11 && api != GraphicsDeviceType.Direct3D12)
				return;

			if(!File.Exists(Path.Combine(IPA.Utilities.UnityGame.NativeLibraryPath, "KlakSpout.dll")))
				return;

			try {
				callback = GetRenderEventCallback();
			} catch(Exception ex) {
				Plugin.Log.Warn($"Spout output unavailable: {ex.Message}");
			}
		}

		readonly string name;
		readonly RenderTexture source;
		readonly RenderTexture buffer;
		readonly CommandBuffer commands;
		readonly IntPtr data;
		RenderTexture input;

		internal SpoutSender(string name, RenderTexture source) {
			this.name = name;
			this.source = source;

			// Spout expects a vertically flipped, single-sample RGBA texture.
			buffer = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.ARGB32);
			if(!buffer.Create())
				return;

			commands = new CommandBuffer { name = "Camera2 Spout" };
			data = Marshal.AllocHGlobal(2 * IntPtr.Size);
			Marshal.WriteIntPtr(data, CreateSender("Camera2 - " + name, source.width, source.height));
			Marshal.WriteIntPtr(data, IntPtr.Size, buffer.GetNativeTexturePtr());
		}

		// A lost render texture invalidates KlakSpout's cached native pointer.
		internal bool Matches(string name, RenderTexture source) =>
			this.name == name && this.source == source && (commands == null || buffer.IsCreated());

		internal void Send(RenderTexture texture) {
			if(commands == null)
				return;

			// Selection changes the input texture, not the Spout channel.
			if(input != texture) {
				input = texture;
				commands.Clear();
				commands.Blit(texture, buffer, new Vector2(1, -1), Vector2.up);
				commands.IssuePluginEventAndData(callback, UpdateSender, data);
			}
			Graphics.ExecuteCommandBuffer(commands);
		}

		// Free the event data on the render thread after KlakSpout processes CloseSender.
		delegate void RenderEvent(int id, IntPtr data);
		static readonly RenderEvent free = (_, ptr) => Marshal.FreeHGlobal(ptr);

		public void Dispose() {
			UnityEngine.Object.Destroy(buffer);
			if(commands == null)
				return;

			commands.Clear();
			commands.IssuePluginEventAndData(callback, CloseSender, data);
			commands.IssuePluginEventAndData(Marshal.GetFunctionPointerForDelegate(free), 0, data);
			Graphics.ExecuteCommandBuffer(commands);
			commands.Release();
		}
	}
}
