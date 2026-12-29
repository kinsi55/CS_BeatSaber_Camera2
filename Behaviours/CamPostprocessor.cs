using Camera2.Interfaces;
using Camera2.Managers;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Camera2.Behaviours {
	enum TransparencyMode { Off, DepthAndColor, Depth, Composite }
	enum DepthSource { Rendered, Scene }

	class Settings_PostProcessing : CameraSubSettings {
		[JsonConverter(typeof(StringEnumConverter))]
		public TransparencyMode? transparencyMode;
		[JsonConverter(typeof(StringEnumConverter))]
		public DepthSource transparencyDepthSource = DepthSource.Scene;
		public float transparencyThreshold;

		internal bool usesDepth => transparencyMode == TransparencyMode.DepthAndColor || transparencyMode == TransparencyMode.Depth;
		internal DepthSource? activeDepth => usesDepth ? transparencyDepthSource : (DepthSource?)null;
	}

	class CamPostProcessor : ScriptableRenderPass {
		static readonly int Threshold = Shader.PropertyToID("_Threshold");
		static readonly int DepthInput = Shader.PropertyToID("_DepthInput");
		static readonly int DepthOnly = Shader.PropertyToID("_DepthOnly");
		static readonly int SceneDepth = Shader.PropertyToID("_SceneDepth");

		static readonly BaseRenderFunc<PassData, UnsafeGraphContext> RenderPass = Render;
		readonly Cam2 cam;
		SpoutSender spout;

#if DEBUG
		enum DepthView { Normal, CameraDepthTexture, SceneDepth, Difference }
		static DepthView view;
		internal static bool showDepth => view != DepthView.Normal;

		internal static void CycleDepthView() {
			bool wasActive = showDepth;
			view = view == DepthView.Difference ? DepthView.Normal : view + 1;
			Plugin.Log.Info($"Camera2 output: {view}");
			Plugin.DepthComparison.SetInt("_Mode", (int)view);
			if(wasActive == showDepth)
				return;

			foreach(var camera in CamManager.cams.Values)
				camera.UpdateRenderTextureAndView();
		}
#else
		internal const bool showDepth = false;
#endif

		class PassData {
			public RenderTexture color;
			public TextureHandle temp, scene, rendered;
			public Settings_PostProcessing settings;
			public SpoutSender spout;
			public bool outline;
		}

		public CamPostProcessor(Cam2 cam) {
			this.cam = cam;
			renderPassEvent = RenderPassEvent.AfterRendering;
		}

		internal void ReleaseSpout() {
			spout?.Dispose();
			spout = null;
		}

		public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData) {
			Middlewares.VMCAvatar.Send(cam);
			if(spout != null && (!cam.settings.spoutOutput || !spout.Matches(cam.name, cam.renderTexture)))
				ReleaseSpout();
			if(!Plugin.ShaderMat_LuminanceKey)
				return;

			if(cam.settings.spoutOutput && SpoutSender.available)
				spout ??= new SpoutSender(cam.name, cam.renderTexture);

			// Run after URP's final blit so it can't overwrite the keyed alpha.
			var resources = frameData.Get<UniversalResourceData>();
			using var builder = graph.AddUnsafePass<PassData>("Camera2 post-processing", out var pass);
			pass.color = cam.renderTexture;
			pass.settings = cam.settings.PostProcessing;
			pass.spout = spout;
			pass.outline = cam.isCurrentlySelectedInSettings;
			builder.UseTexture(resources.activeColorTexture, AccessFlags.ReadWrite);

			// After the final blit activeDepthTexture points at the output, not the scene.
			pass.scene = requiresIntermediateTexture ? resources.cameraDepth : TextureHandle.nullHandle;
			pass.rendered = showDepth || pass.settings.activeDepth == DepthSource.Rendered
				? resources.cameraDepthTexture : TextureHandle.nullHandle;
			if(pass.scene.IsValid())
				builder.UseTexture(pass.scene);
			if(pass.rendered.IsValid())
				builder.UseTexture(pass.rendered);

			var desc = cam.renderTexture.descriptor;
			desc.depthBufferBits = 0;
			desc.msaaSamples = 1;
			pass.temp = builder.CreateTransientTexture(new TextureDesc(desc) { name = "Camera2 keyed color" });
			builder.SetRenderFunc(RenderPass);
		}

		static void Render(PassData pass, UnsafeGraphContext context) {
			var key = Plugin.ShaderMat_LuminanceKey;
#if DEBUG
			if(showDepth)
				key = Plugin.DepthComparison;
			else
#endif
			{
				key.SetFloat(Threshold, pass.settings.transparencyThreshold);
				key.SetFloat(DepthOnly, pass.settings.transparencyMode == TransparencyMode.Depth ? 1 : 0);
				key.SetFloat(DepthInput, pass.scene.IsValid() ? 2 : pass.rendered.IsValid() ? 1 : 0);
			}

			if(pass.scene.IsValid()) {
				RenderTexture depth = pass.scene;
				if(depth.bindTextureMS)
					key.EnableKeyword("CAM2_DEPTH_MS");
				else
					key.DisableKeyword("CAM2_DEPTH_MS");
				key.SetTexture(SceneDepth, depth, RenderTextureSubElement.Depth);
			}
			if(pass.rendered.IsValid())
				key.SetTexture("_CameraDepthTexture", (Texture)pass.rendered);

			// The bundled shaders expect the legacy _MainTex blit convention.
			var cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
			cmd.Blit(pass.color, pass.temp, key);
			// Share the keyed image without the settings outline.
			pass.spout?.Send(cmd, pass.temp);
			if(pass.outline && !showDepth)
				cmd.Blit(pass.temp, pass.color, Plugin.ShaderMat_Outline);
			else
				cmd.Blit(pass.temp, pass.color);
		}
	}
}
