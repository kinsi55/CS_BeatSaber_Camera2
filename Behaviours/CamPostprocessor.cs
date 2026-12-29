using Camera2.Interfaces;
using Camera2.Managers;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;
using UnityEngine.Rendering;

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

	class CamPostProcessor : MonoBehaviour {
		static readonly int Threshold = Shader.PropertyToID("_Threshold");
		static readonly int DepthInput = Shader.PropertyToID("_DepthInput");
		static readonly int DepthOnly = Shader.PropertyToID("_DepthOnly");
		static readonly int SceneDepth = Shader.PropertyToID("_SceneDepth");

		Cam2 cam;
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

		// Keep automatic color resolve for the game effects, but preserve every depth sample.
		void OnPreCull() {
			if(cam.sceneDepth != null)
				cam.UCamera.SetTargetBuffers(cam.renderTexture.colorBuffer, cam.sceneDepth.depthBuffer);
		}

		void BindDepth(Material material) {
			if(cam.sceneDepth.bindTextureMS)
				material.EnableKeyword("CAM2_DEPTH_MS");
			else
				material.DisableKeyword("CAM2_DEPTH_MS");
			material.SetTexture(SceneDepth, cam.sceneDepth, RenderTextureSubElement.Depth);
		}

		void OnPostRender() {
			// SetTargetBuffers clears targetTexture. Restore it before the first OnRenderImage.
			if(cam.sceneDepth != null)
				cam.UCamera.targetTexture = cam.renderTexture;
		}

		public void Init(Cam2 cam) => this.cam = cam;

		void OnDisable() => ReleaseSpout();

		void ReleaseSpout() {
			spout?.Dispose();
			spout = null;
		}

		void OnRenderImage(RenderTexture source, RenderTexture dest) {
			RenderTexture beforeOutline = null;
			var key = Plugin.ShaderMat_LuminanceKey;
#if DEBUG
			if(showDepth) {
				BindDepth(Plugin.DepthComparison);
				Graphics.Blit(source, dest, Plugin.DepthComparison);
			} else
#endif
			if(enabled && key) {
				var settings = cam.settings.PostProcessing;
				key.SetFloat(Threshold, settings.transparencyThreshold);
				key.SetFloat(DepthOnly, settings.transparencyMode == TransparencyMode.Depth ? 1 : 0);
				key.SetFloat(DepthInput, !settings.usesDepth ? 0 : cam.sceneDepth != null ? 2 : 1);
				if(cam.sceneDepth != null)
					BindDepth(key);

				if(cam.isCurrentlySelectedInSettings) {
					beforeOutline = RenderTexture.GetTemporary(source.descriptor);
					Graphics.Blit(source, beforeOutline, key);
					Graphics.Blit(beforeOutline, dest, Plugin.ShaderMat_Outline);
				} else {
					Graphics.Blit(source, dest, key);
				}
			} else {
				Graphics.Blit(source, dest);
			}

			if(spout != null && (!cam.settings.spoutOutput || !spout.Matches(cam.name, cam.renderTexture)))
				ReleaseSpout();
			if(cam.settings.spoutOutput && SpoutSender.available)
				(spout ??= new SpoutSender(cam.name, cam.renderTexture)).Send(beforeOutline ?? cam.renderTexture);
			if(beforeOutline != null)
				RenderTexture.ReleaseTemporary(beforeOutline);

			Middlewares.VMCAvatar.Send(cam);
		}
	}
}
