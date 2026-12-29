using Camera2.Behaviours;
using Camera2.HarmonyPatches;
using Camera2.Interfaces;
using Camera2.Managers;
using Camera2.SDK;
using Camera2.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Linq;
using UnityEngine;

namespace Camera2.Configuration {
	public enum CameraType {
		FirstPerson,
		Attached, //Unused for now, but mostly implemented - For parenting to arbitrary things like possibly to a saber, etc.
		Positionable,
		Follower
	}
	public enum WallVisiblity {
		Visible,
		Transparent,
		Hidden
	}
	enum WorldCamVisibility {
		Visible = 0,
		//Always = 0,
		HiddenWhilePlaying,
		Hidden = 2,
		//Never = 2
	}
	public enum NoteVisibility {
		Hidden,
		Visible,
		ForceCustomNotes
	}
	public enum AvatarVisibility {
		Hidden,
		Visible,
		ForceVisibleInFP
	}

	[JsonObject(MemberSerialization.OptIn)]
	public class GameObjects {
		private CameraSettings parentSetting;
		internal GameObjects(CameraSettings parentSetting) {
			this.parentSetting = parentSetting;
		}

		public GameObjects GetCopy() {
			var x = new GameObjects(null);
			x._Walls = _Walls;
			x._Debris = _Debris;
			x._UI = _UI;
			x._Avatar = _Avatar;
			x._Floor = _Floor;
			x._CutParticles = _CutParticles;
			x._Notes = _Notes;
			return x;
		}

		[JsonConverter(typeof(StringEnumConverter)), JsonProperty("Walls")]
		private WallVisiblity _Walls = WallVisiblity.Visible;
		[JsonProperty("Debris")]
		private bool _Debris = true; //Maybe make Enum w/ Show / Hide / Linked like in Cam Plus
		[JsonProperty("UI")]
		private bool _UI = true;
		[JsonConverter(typeof(StringEnumConverterMigrateFromBool)), JsonProperty("Avatar")]
		private AvatarVisibility _Avatar = AvatarVisibility.Visible;
		[JsonProperty("Floor")]
		private bool _Floor = true;
		[JsonProperty("CutParticles")]
		private bool _CutParticles = true;
		[JsonConverter(typeof(StringEnumConverterMigrateFromBool)), JsonProperty("Notes")]
		private NoteVisibility _Notes = NoteVisibility.Visible;
		[JsonProperty("EverythingElse")]
		private bool _EverythingElse = true;
		[JsonProperty("Sabers")]
		private bool _Sabers = true;


		public WallVisiblity Walls { get => _Walls; set { _Walls = value; parentSetting?.ApplyLayerBitmask(); } }
		public bool Debris { get => _Debris; set { _Debris = value; parentSetting?.ApplyLayerBitmask(); } }
		public bool UI { get => _UI; set { _UI = value; parentSetting?.ApplyLayerBitmask(); } }
		public AvatarVisibility Avatar { get => _Avatar; set { _Avatar = value; parentSetting?.ApplyLayerBitmask(); } }
		public bool Floor { get => _Floor; set { _Floor = value; parentSetting?.ApplyLayerBitmask(); } }
		public bool CutParticles { get => _CutParticles; set { _CutParticles = value; parentSetting?.ApplyLayerBitmask(); } }
		public NoteVisibility Notes { get => _Notes; set { _Notes = value; parentSetting?.ApplyLayerBitmask(); } }
		public bool Sabers { get { return _Sabers; } set { _Sabers = value; parentSetting.ApplyLayerBitmask(); } }
		public bool EverythingElse { get { return _EverythingElse; } set { _EverythingElse = value; parentSetting.ApplyLayerBitmask(); } }
	}

	class Settings_Multiplayer : CameraSubSettings {
		public bool followSpectatorPlattform = true;
	}

	class Settings_ModmapExtensions : CameraSubSettings {
		public bool moveWithMap = true;
		public bool autoOpaqueWalls = false;
		public bool autoHideHUD = false;

		public bool ShouldSerializemoveWithMap() => settings.type == CameraType.Positionable;
	}

	class CameraSettings {
		internal Cam2 cam { get; private set; }
		internal bool isLoaded { get; private set; } = false;

		internal OverrideToken overrideToken = null;

		public CameraSettings(Cam2 cam) {
			this.cam = cam;

			_visibleObjects = new GameObjects(this);

			Multiplayer = CameraSubSettings.GetFor<Settings_Multiplayer>(this);
			Smoothfollow = CameraSubSettings.GetFor<Settings_Smoothfollow>(this);
			ModmapExtensions = CameraSubSettings.GetFor<Settings_ModmapExtensions>(this);
			Follow360 = CameraSubSettings.GetFor<Settings_Follow360>(this);
			VMCProtocol = CameraSubSettings.GetFor<Settings_VMCAvatar>(this);
		}

		public void Load(bool loadConfig = true) {
			isLoaded = false;
			PostProcessing = CameraSubSettings.GetFor<Settings_PostProcessing>(this);
			// Set default value incase they're not loaded from JSON
			FOV = 90f;

			if(System.IO.File.Exists(cam.configPath)) {
				if(loadConfig)
					JsonConvert.PopulateObject(System.IO.File.ReadAllText(cam.configPath), this, JsonHelpers.leanDeserializeSettings);
			} else {
				layer = CamManager.cams.Count == 0 ? 1 : CamManager.cams.Max(x => x.Value.settings.layer) + 1;
			}
			// Older configs used a zero threshold to disable transparency.
			PostProcessing.transparencyMode ??= PostProcessing.transparencyThreshold > 0 ? TransparencyMode.DepthAndColor : TransparencyMode.Off;

			// We always save after loading, even if its a fresh load. This will make sure to migrate configs after updates.
#if !DEV
			Save();
#endif

			viewRect ??= new ScreenRect(0, 0, 1, 1, false);

			ApplyPositionAndRotation();
			ApplyLayerBitmask();
			if(cam.isActiveAndEnabled)
				cam.UpdateWorldCameraVisibility();

			isLoaded = true;
			cam.UpdateRenderTextureAndView();
		}

		public void Save() {
			if(cam == null)
				return;
			try {
				System.IO.File.WriteAllText(cam.configPath, JsonConvert.SerializeObject(this, Formatting.Indented));
			} catch(Exception ex) {
				Plugin.Log.Error($"Failed to save Config for Camera {cam.name}:");
				Plugin.Log.Error(ex);
			}
		}

		public void Reload() {
			Load();
			cam.movementScript.Reset();
		}

		internal Vector3 effectivePosition => overrideToken?.position ?? targetPos;

		public void ApplyPositionAndRotation() {
			// Follower already uses its position when calculating the aim.
			cam.transformchain.offset = new Pose(
				type == CameraType.Follower ? Vector3.zero : effectivePosition,
				Quaternion.Euler(overrideToken?.rotation ?? targetRot));

			// Force pivoting offset for 360 Levels - Non-Pivoting offset on 360 levels just looks outright trash
			cam.transformchain.absoluteOffset = !canPosition && !Smoothfollow.pivotingOffset && !HookLeveldata.is360Level;
		}

		public void ApplyLayerBitmask() {
			VisibilityMasks maskBuilder = visibleObjects.EverythingElse ? (VisibilityMasks)CamManager.clearedBaseCullingMask : 0;

			if(visibleObjects.Walls == WallVisiblity.Visible || (ModmapExtensions.autoOpaqueWalls && HookLeveldata.isModdedMap)) {
				maskBuilder |= VisibilityMasks.Walls | VisibilityMasks.WallTextures;
			} else if(visibleObjects.Walls == WallVisiblity.Transparent) {
				maskBuilder |= VisibilityMasks.Walls;
			}

			if(visibleObjects.Notes != NoteVisibility.Hidden) {
				if(visibleObjects.Notes == NoteVisibility.ForceCustomNotes && CustomNotesUtil.HasHMDOnlyEnabled()) {
					maskBuilder |= VisibilityMasks.CustomNotes;
				} else {
					maskBuilder |= VisibilityMasks.Notes;
				}
			}

			if(visibleObjects.Avatar != AvatarVisibility.Hidden) {
				maskBuilder |= VisibilityMasks.Avatar;

				maskBuilder |= (type == CameraType.FirstPerson && visibleObjects.Avatar != AvatarVisibility.ForceVisibleInFP) ? VisibilityMasks.FirstPersonAvatar : VisibilityMasks.ThirdPersonAvatar;
			}

			if(visibleObjects.Floor) maskBuilder |= VisibilityMasks.Floor | VisibilityMasks.PlayerPlattform;
			if(visibleObjects.Debris) maskBuilder |= VisibilityMasks.Debris;
			if(visibleObjects.CutParticles) maskBuilder |= VisibilityMasks.CutParticles;
			if(visibleObjects.Sabers) maskBuilder |= VisibilityMasks.Sabers;
			if(visibleObjects.UI && (!ModmapExtensions.autoHideHUD || !HookLeveldata.isModdedMap))
				maskBuilder |= VisibilityMasks.UI;

			if(cam.UCamera.cullingMask != (int)maskBuilder)
				cam.UCamera.cullingMask = (int)maskBuilder;
		}

		internal bool canPosition => type == CameraType.Positionable || type == CameraType.Follower;

		private CameraType _type = CameraType.FirstPerson;
		[JsonConverter(typeof(StringEnumConverter))]
		public CameraType type {
			get => _type;
			set {
				_type = value;

				if(!isLoaded)
					return;
				cam.UpdateWorldCameraVisibility();
				ApplyLayerBitmask();
				// Pos / Rot is applied differently depending on if its a FP or TP cam
				ApplyPositionAndRotation();
			}
		}

		private WorldCamVisibility _worldCamVisibility = WorldCamVisibility.HiddenWhilePlaying;
		[JsonConverter(typeof(StringEnumConverter))]
		public WorldCamVisibility worldCamVisibility {
			get => _worldCamVisibility;
			set {
				_worldCamVisibility = value;
				if(isLoaded)
					cam.UpdateWorldCameraVisibility();
			}
		}

		public bool ShouldSerializeworldCamVisibility() => canPosition;

		private float _previewScreenSize = 0.3f;
		public float previewScreenSize {
			get => _previewScreenSize;
			set {
				_previewScreenSize = Mathf.Clamp(value, 0.3f, 3f);
				if(isLoaded)
					cam.worldCam.SetPreviewPositionAndSize();
			}
		}

		private bool _worldCamUnderScreen = true;
		public bool worldCamUnderScreen {
			get => _worldCamUnderScreen;
			set {
				_worldCamUnderScreen = value;
				if(isLoaded)
					cam.worldCam.SetPreviewPositionAndSize();
			}
		}

		public bool ShouldSerializepreviewScreenSize() => canPosition;
		public bool ShouldSerializeworldCamUnderScreen() => canPosition;

		float configuredFOV;
		public float FOV {
			get => configuredFOV;
			set {
				configuredFOV = cam.UCamera.fieldOfView = value;
				cam.UCamera.orthographicSize = value * 0.0333f;
			}
		}

		internal float effectiveFOV => overrideToken?.FOV ?? FOV;

		public bool spoutOutput;

		int _layer = 1;
		public int layer {
			get => _layer;
			set {
				_layer = value;
				if(isLoaded)
					CamManager.customScreen.Invalidate();
			}
		}

		private int _antiAliasing = 2;
		public int antiAliasing {
			get => _antiAliasing;
			set {
				_antiAliasing = Mathf.Clamp(value, 1, 8);
				cam.UpdateRenderTextureAndView();
			}
		}

		private float _renderScale = 1.3f;
		public float renderScale {
			get => _renderScale;
			set {
				_renderScale = Mathf.Clamp(value, 0.2f, 3f);
				cam.UpdateRenderTextureAndView();
			}
		}

		public bool orthographic {
			get => cam.UCamera.orthographic;
			set => cam.UCamera.orthographic = value;
		}

		public float farZ {
			get => cam.UCamera.farClipPlane;
			set {
				/* TODO: Remove this at some point 😀
				 * Ingame farZ changed to 5k from 1k at some point without me noticing
				 */
				if(value >= 1000f)
					value = 5000f;

				cam.UCamera.farClipPlane = value;
			}
		}

		public float nearZ {
			get => cam.UCamera.nearClipPlane;
			set => cam.UCamera.nearClipPlane = value;
		}

		[JsonProperty("visibleObjects")]
		private GameObjects _visibleObjects;
		[JsonIgnore]
		public GameObjects visibleObjects => overrideToken?.visibleObjects ?? _visibleObjects;


		internal class ScreenRect {
			public float x;
			public float y;
			public float width;
			public float height;
			public bool locked;

			public ScreenRect(float x, float y, float width, float height, bool locked) {
				this.x = x;
				this.y = y;
				this.width = width;
				this.height = height;
				this.locked = locked;
			}

			public Rect ToRect() => new Rect(x, y, width, height);
		}

		[JsonConverter(typeof(ScreenRectConverter)), JsonProperty("viewRect")]
		ScreenRect _viewRectCfg {
			get => viewRect; set {
				value.width = Math.Min(2, Math.Abs(value.width));
				value.height = Math.Min(2, Math.Abs(value.height));

				var _x = value.width * .75f;
				var _y = value.height * .75f;

				value.x = Mathf.Clamp(value.x, -_x, Math.Max(0.75f, 1 - _x));
				value.y = Mathf.Clamp(value.y, -_y, Math.Max(0.75f, 1 - _y));

				viewRect = value;
			}
		}

		[JsonIgnore]
		internal ScreenRect viewRect { get; private set; }

		public void SetViewRect(float? x, float? y, float? width, float? height) {
			viewRect.x = x ?? viewRect.x;
			viewRect.y = y ?? viewRect.y;
			viewRect.width = width ?? viewRect.width;
			viewRect.height = height ?? viewRect.height;

			_viewRectCfg = viewRect;

			cam.UpdateRenderTextureAndView();
		}

		internal bool isScreenLocked {
			get => viewRect.locked;
			set => viewRect.locked = value;
		}

		public Settings_Multiplayer Multiplayer { get; private set; }
		public Settings_Smoothfollow Smoothfollow { get; private set; }
		public Settings_ModmapExtensions ModmapExtensions { get; private set; }
		public Settings_Follow360 Follow360 { get; private set; }
		public Settings_VMCAvatar VMCProtocol { get; private set; }
		public Settings_PostProcessing PostProcessing { get; private set; }

		public bool ShouldSerializeFollow360() => type == CameraType.Positionable;
		public bool ShouldSerializeSmoothfollow() => type != CameraType.Positionable;
		public bool ShouldSerializeVMCProtocol() => canPosition;

		[JsonConverter(typeof(Vector3Converter))]
		public Vector3 targetPos;
		[JsonConverter(typeof(Vector3Converter))]
		public Vector3 targetRot;

		public Settings_MovementScript MovementScript { get; private set; } = new Settings_MovementScript();

		internal bool supportsMovementScript => type == CameraType.Positionable || type == CameraType.Attached;
		public bool ShouldSerializeMovementScript() => supportsMovementScript;
	}
}
