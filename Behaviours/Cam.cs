using Camera2.Configuration;
using Camera2.HarmonyPatches;
using Camera2.Middlewares;
using Camera2.UI;
using Camera2.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Camera2.Behaviours {

#if DEBUG
	public
#endif
	class Cam2 : MonoBehaviour {
		internal new string name { get; private set; } = null;
		internal string configPath { get => ConfigUtil.GetCameraPath(name); }

		internal bool isCurrentlySelectedInSettings => Coordinator.instance && Coordinator.instance.settingsView.isActiveAndEnabled && SettingsView.cam == this;

		internal Camera UCamera { get; private set; } = null;
		internal CameraSettings settings { get; private set; } = null;
		internal RenderTexture renderTexture { get; private set; } = null;

		internal CameraDesktopView previewImage { get; private set; } = null;
		internal PositionableCam worldCam { get; private set; } = null;

		Smoothfollow follow;
		readonly Follow360 follow360 = new Follow360();
		internal MovementScriptProcessor movementScript { get; private set; }

		internal TransformChain transformchain;

		public void Awake() {
			DontDestroyOnLoad(gameObject);
		}

		internal void UpdateRenderTextureAndView() {
			var w = (int)Math.Round(settings.viewRect.width * Screen.width * settings.renderScale);
			var h = (int)Math.Round(settings.viewRect.height * Screen.height * settings.renderScale);

			var sizeChanged = renderTexture == null || renderTexture.width != w || renderTexture.height != h || renderTexture.antiAliasing != settings.antiAliasing;

			if(sizeChanged) {
				if(renderTexture != null)
					renderTexture.Release();

				renderTexture = new RenderTexture(w, h, 24) { //, RenderTextureFormat.ARGB32
					useMipMap = false,
					antiAliasing = settings.antiAliasing,
					anisoLevel = 1,
					useDynamicScale = false
				};

				UCamera.aspect = (float)w / (float)h;
				UCamera.targetTexture = renderTexture;
				if(worldCam != null)
					worldCam.SetSource(this);
			}

			if(previewImage != null && (sizeChanged || previewImage.rekt.anchorMin != settings.viewRect.MinAnchor()))
				previewImage.SetSource(this);
		}

		internal void ShowWorldCamIfNecessary() {
			if(worldCam == null)
				return;

			bool doShowCam =
				settings.type == Configuration.CameraType.Positionable &&
				settings.worldCamVisibility != WorldCamVisibility.Hidden &&
				(settings.worldCamVisibility != WorldCamVisibility.HiddenWhilePlaying || !SceneUtil.isSongPlaying);

			worldCam.gameObject.SetActive(doShowCam || (UI.SettingsView.cam == this && settings.type == Configuration.CameraType.Positionable));
		}

		internal void UpdateDepthTextureActive() {
			if(UCamera != null)
				UCamera.depthTextureMode = HookSettingsManager.useDepthTexture || settings?.PostProcessing.forceDepthTexture == true ? DepthTextureMode.Depth : DepthTextureMode.None;
		}

		static readonly HashSet<string> CameraBehavioursToDestroy = new HashSet<string>() { 
			"AudioListener", "LIV", "MeshCollider", "TrackedPoseDriver", "DepthTextureController",
			"FirstPersonFlyingController", "SimpleCameraController"
		};

		public void Init(string name, CameraDesktopView presentor = null, bool loadConfig = false, bool rename = false) {
			if(this.name != null) {
				if(rename) {
					this.name = name;
					if(loadConfig) settings.Load(true);
				}
				return;
			}

			this.name = name;
			previewImage = presentor;

			var camClone = Instantiate(HookMainCamera.current.gameObject, Vector3.zero, Quaternion.identity, transform);
			camClone.name = "Cam";

			// CamManager keeps the root inactive. MainCamera.Awake and OnEnable
			// would register this clone as LIV's headset camera (#140).
			DestroyImmediate(camClone.GetComponent<MainCamera>());

			while(camClone.transform.childCount > 0)
				DestroyImmediate(camClone.transform.GetChild(0).gameObject);

			foreach(var component in camClone.GetComponents<Component>())
				if(component != null && CameraBehavioursToDestroy.Contains(component.GetType().Name))
					DestroyImmediate(component);

			UCamera = camClone.GetComponent<Camera>();
			UCamera.farClipPlane = 5000f;
			UCamera.enabled = true;
			UCamera.tag = "Untagged";
			UCamera.clearFlags = CameraClearFlags.SolidColor;
			UCamera.stereoTargetEye = StereoTargetEyeMask.None;
			UpdateDepthTextureActive();

			transformchain = new TransformChain(UCamera.transform);

			worldCam = new GameObject("WorldCam").AddComponent<PositionableCam>();
			worldCam.transform.parent = camClone.transform;

			settings = new CameraSettings(this);
			settings.Load(loadConfig);

			follow = new Smoothfollow(settings);
			movementScript = new MovementScriptProcessor(this);
			camClone.AddComponent<CamPostProcessor>().Init(this);
		}

		private void LateUpdate() {
			UCamera.enabled = follow.TryGetPose(out transformchain.origin);
			if(!UCamera.enabled)
				return;

			transformchain.origin.rotation *= follow360.GetRotation(settings);
			movementScript.Apply();
			transformchain.Calculate();
		}

		private void OnEnable() {
			if(previewImage != null)
				previewImage.gameObject.SetActive(true);
			ShowWorldCamIfNecessary();
		}

		private void OnDisable() {
			follow.Reset();
			follow360.Reset();
			movementScript.Reset();

			if(previewImage != null)
				previewImage.gameObject.SetActive(false);

			ShowWorldCamIfNecessary();
		}

		internal bool destroying { get; private set; } = false;
		private void OnDestroy() {
			destroying = true;
			gameObject.SetActive(false);

			if(previewImage != null) Destroy(previewImage.gameObject);
			Destroy(gameObject);
		}
	}
}
