using Camera2.Configuration;
using Camera2.HarmonyPatches;
using Camera2.Middlewares;
using Camera2.Managers;
using Camera2.UI;
using Camera2.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Camera2.Behaviours {

#if DEBUG
	public
#endif
	class Cam2 : MonoBehaviour {
		internal new string name { get; set; }
		internal string configPath { get => ConfigUtil.GetCameraPath(name); }

		internal bool isCurrentlySelectedInSettings => CameraUI.selectedCamera == this && CameraUI.settingsView && CameraUI.settingsView.isActiveAndEnabled;

		internal Camera UCamera { get; private set; } = null;
		internal CameraSettings settings { get; private set; } = null;
		internal RenderTexture renderTexture { get; private set; } = null;
		internal CompositeBackground composite;

		internal PositionableCam worldCam { get; private set; } = null;

		Smoothfollow follow;
		UniversalAdditionalCameraData cameraData;
		CamPostProcessor postProcessor;
		readonly Follow360 follow360 = new Follow360();
		internal MovementScriptProcessor movementScript { get; private set; }

		internal TransformChain transformchain;

		public void Awake() {
			DontDestroyOnLoad(gameObject);
		}

		internal void UpdateRenderTextureAndView() {
			if(!settings.isLoaded)
				return;

			var w = (int)Math.Round(settings.viewRect.width * Screen.width * settings.renderScale);
			var h = (int)Math.Round(settings.viewRect.height * Screen.height * settings.renderScale);

			UpdateDepthTextureActive();
			CamManager.customScreen.Invalidate();
			if(renderTexture != null && renderTexture.width == w && renderTexture.height == h && renderTexture.antiAliasing == settings.antiAliasing)
				return;

			if(renderTexture != null)
				Destroy(renderTexture);

			renderTexture = new RenderTexture(w, h, 24) {
				antiAliasing = settings.antiAliasing
			};

			UCamera.aspect = (float)w / h;
			UCamera.targetTexture = renderTexture;
			worldCam.SetSource(this);
		}

		internal void UpdateWorldCameraVisibility() {
			var visibility = settings.worldCamVisibility;
			worldCam.gameObject.SetActive(settings.canPosition && (
				CameraUI.selectedCamera == this || visibility == WorldCamVisibility.Visible ||
				visibility == WorldCamVisibility.HiddenWhilePlaying && !SceneUtil.isSongPlaying));
		}

		internal void UpdateDepthTextureActive() {
			bool depth = CamPostProcessor.showDepth || HookSettingsManager.useDepthTexture || settings.PostProcessing.activeDepth == DepthSource.Rendered;
			UCamera.depthTextureMode = depth ? DepthTextureMode.Depth : DepthTextureMode.None;
			cameraData.requiresDepthTexture = depth;
			postProcessor.requiresIntermediateTexture = CamPostProcessor.showDepth || settings.PostProcessing.activeDepth == DepthSource.Scene;
		}

		static readonly HashSet<string> CameraBehavioursToDestroy = new HashSet<string>() { 
			"AudioListener", "LIV", "MeshCollider", "TrackedPoseDriver", "DepthTextureController",
			"FirstPersonFlyingController"
		};

		public void Init(string name, bool loadConfig) {
			this.name = name;

			var camClone = Instantiate(HookMainCamera.current.gameObject, Vector3.zero, Quaternion.identity, transform);
			camClone.name = "Cam";

			// CamManager keeps the root inactive. MainCamera.Awake and OnEnable
			// would register this clone as LIV's headset camera (#140).
			DestroyImmediate(camClone.GetComponent<MainCamera>());

			while(camClone.transform.childCount > 0)
				DestroyImmediate(camClone.transform.GetChild(0).gameObject);

			foreach(var component in camClone.GetComponents<Component>())
				if(component != null && (component.GetType() == HookFPFCToggle.siraController || CameraBehavioursToDestroy.Contains(component.GetType().Name)))
					DestroyImmediate(component);

			UCamera = camClone.GetComponent<Camera>();
			UCamera.farClipPlane = 5000f;
			UCamera.enabled = true;
			UCamera.tag = "Untagged";
			UCamera.clearFlags = CameraClearFlags.SolidColor;
			cameraData = UCamera.GetUniversalAdditionalCameraData();
			cameraData.allowXRRendering = false;

			transformchain = new TransformChain(UCamera.transform);

			worldCam = new GameObject("WorldCam").AddComponent<PositionableCam>();
			worldCam.transform.parent = camClone.transform;

			settings = new CameraSettings(this);
			postProcessor = new CamPostProcessor(this);
			settings.Load(loadConfig);

			follow = new Smoothfollow(settings);
			movementScript = new MovementScriptProcessor(this);
		}

		private void LateUpdate() {
			UCamera.enabled = follow.TryGetPose(out transformchain.origin, out transformchain.playerSpace);
			if(!UCamera.enabled)
				return;

			transformchain.origin.rotation *= follow360.GetRotation(settings);
			movementScript.Apply();
			transformchain.Calculate(movementScript.fromOrigin);
		}

		void BeginCameraRendering(ScriptableRenderContext context, Camera camera) {
			if(camera != UCamera)
				return;

			var renderer = cameraData.scriptableRenderer;
			if(composite != null)
				renderer.EnqueuePass(composite);
			renderer.EnqueuePass(postProcessor);
		}

		private void OnEnable() {
			RenderPipelineManager.beginCameraRendering += BeginCameraRendering;
			CamManager.customScreen.Invalidate();
			UpdateWorldCameraVisibility();
		}

		private void OnDisable() {
			RenderPipelineManager.beginCameraRendering -= BeginCameraRendering;
			postProcessor.ReleaseSpout();
			composite = null;
			follow.Reset();
			follow360.Reset();
			movementScript.Reset();

			CamManager.customScreen.Invalidate();
		}

		private void OnDestroy() => Destroy(renderTexture);
	}
}
