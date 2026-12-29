using BeatSaberMarkupLanguage.Attributes;
using Camera2.Behaviours;
using Camera2.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Camera2.UI {
	partial class SettingsView {
		static readonly List<object> types = new List<object> { CameraType.FirstPerson, CameraType.Positionable, CameraType.Follower };
		static readonly List<object> transparencyModes = Enum.GetValues(typeof(TransparencyMode)).Cast<object>().ToList();
		static readonly List<object> depthSources = new List<object> { DepthSource.Rendered, DepthSource.Scene };
		static readonly List<object> antiAliasingLevels = new List<object> { 1, 2, 4, 8 };
		static readonly List<object> worldCamVisibilities = Enum.GetValues(typeof(WorldCamVisibility)).Cast<object>().ToList();
		static readonly List<object> visibilities_Walls = Enum.GetValues(typeof(WallVisiblity)).Cast<object>().ToList();
		static readonly List<object> visibilities_Notes = Enum.GetValues(typeof(NoteVisibility)).Cast<object>().ToList();
		static readonly List<object> visibilities_Avatar = Enum.GetValues(typeof(AvatarVisibility)).Cast<object>().ToList();

		internal WorldCamVisibility worldCamVisibility { get => cam.settings.worldCamVisibility; set => cam.settings.worldCamVisibility = value; }
		internal float FOV { get => cam.settings.effectiveFOV; set => cam.settings.FOV = value; }
		internal float renderScale { get => cam.settings.renderScale; set => cam.settings.renderScale = value; }
		internal int antiAliasing { get => cam.settings.antiAliasing; set => cam.settings.antiAliasing = value; }
		internal float previewSize { get => cam.settings.previewScreenSize; set => cam.settings.previewScreenSize = value; }

		internal float zOffset {
			get => cam.settings.targetPos.z;
			set {
				cam.settings.targetPos.z = value;
				cam.settings.ApplyPositionAndRotation();
			}
		}

		internal float xRotation {
			get => cam.settings.targetRot.x;
			set {
				cam.settings.targetRot.x = value;
				cam.settings.ApplyPositionAndRotation();
			}
		}

		internal bool misc_pivotingOffset { get => cam.settings.Smoothfollow.pivotingOffset; set => cam.settings.Smoothfollow.pivotingOffset = value; }
		internal bool viewRect_isLocked { get => cam.settings.isScreenLocked; set => cam.settings.isScreenLocked = value; }

		internal WallVisiblity visibility_Walls { get => cam.settings.visibleObjects.Walls; set => cam.settings.visibleObjects.Walls = value; }
		internal NoteVisibility visibility_Notes { get => cam.settings.visibleObjects.Notes; set => cam.settings.visibleObjects.Notes = value; }
		internal bool visibility_Debris { get => cam.settings.visibleObjects.Debris; set => cam.settings.visibleObjects.Debris = value; }
		internal bool visibility_UI { get => cam.settings.visibleObjects.UI; set => cam.settings.visibleObjects.UI = value; }
		internal AvatarVisibility visibility_Avatar { get => cam.settings.visibleObjects.Avatar; set => cam.settings.visibleObjects.Avatar = value; }
		internal bool visibility_Floor { get => cam.settings.visibleObjects.Floor; set => cam.settings.visibleObjects.Floor = value; }
		internal bool visibility_CutParticles { get => cam.settings.visibleObjects.CutParticles; set => cam.settings.visibleObjects.CutParticles = value; }
		internal bool visibility_Sabers { get => cam.settings.visibleObjects.Sabers; set => cam.settings.visibleObjects.Sabers = value; }
		internal bool visibility_EverythingElse { get => cam.settings.visibleObjects.EverythingElse; set => cam.settings.visibleObjects.EverythingElse = value; }

		[UIAction("SetRenderDistanceNear")] void SetRenderDistanceNear() => cam.settings.farZ = 6f;
		[UIAction("SetRenderDistanceShort")] void SetRenderDistanceShort() => cam.settings.farZ = 10f;
		[UIAction("SetRenderDistanceUnlimited")] void SetRenderDistanceUnlimited() => cam.settings.farZ = 5000f;

		internal bool smoothFollow_forceUpright {
			get => cam.settings.Smoothfollow.limits.rot_z == "0:0";
			set {
				if(value) {
					cam.settings.Smoothfollow.limits.rot_z = "0:0";
				} else {
					cam.settings.Smoothfollow.limits.rot_z_min = float.NegativeInfinity;
					cam.settings.Smoothfollow.limits.rot_z_max = float.PositiveInfinity;
				}
			}
		}
		internal bool smoothFollow_followReplayPosition { get => cam.settings.Smoothfollow.followReplayPosition; set => cam.settings.Smoothfollow.followReplayPosition = value; }
		internal float smoothFollow_position { get => cam.settings.Smoothfollow.position; set => cam.settings.Smoothfollow.position = value; }
		internal float smoothFollow_rotation { get => cam.settings.Smoothfollow.rotation; set => cam.settings.Smoothfollow.rotation = value; }

		internal bool modmapExt_moveWithMap { get => cam.settings.ModmapExtensions.moveWithMap; set => cam.settings.ModmapExtensions.moveWithMap = value; }
		internal bool modmapExt_autoOpaqueWalls { get => cam.settings.ModmapExtensions.autoOpaqueWalls; set => cam.settings.ModmapExtensions.autoOpaqueWalls = value; }
		internal bool modmapExt_autoHideHUD { get => cam.settings.ModmapExtensions.autoHideHUD; set => cam.settings.ModmapExtensions.autoHideHUD = value; }

		internal bool follow360_moveWithMap { get => cam.settings.Follow360.enabled; set => cam.settings.Follow360.enabled = value; }
		internal float follow360_smoothing { get => cam.settings.Follow360.smoothing; set => cam.settings.Follow360.smoothing = value; }

		[UIAction("formatTransparencyMode")]
		string FormatTransparencyMode(TransparencyMode mode) => mode == TransparencyMode.DepthAndColor ? "Depth + Color" : mode.ToString();

		internal TransparencyMode postprocessing_transparencyMode {
			get => cam.settings.PostProcessing.transparencyMode.Value;
			set {
				cam.settings.PostProcessing.transparencyMode = value;
				cam.UpdateRenderTextureAndView();
				NotifyPropertyChanged(nameof(usesDepth));
				NotifyPropertyChanged(nameof(usesColorThreshold));
			}
		}
		internal DepthSource postprocessing_transparencyDepthSource {
			get => cam.settings.PostProcessing.transparencyDepthSource;
			set {
				cam.settings.PostProcessing.transparencyDepthSource = value;
				cam.UpdateRenderTextureAndView();
			}
		}
		internal float postprocessing_transparencyThreshold {
			get => cam.settings.PostProcessing.transparencyThreshold;
			set => cam.settings.PostProcessing.transparencyThreshold = value;
		}
		internal bool usesDepth => cam.settings.PostProcessing.usesDepth;
		internal bool usesColorThreshold => cam.settings.PostProcessing.transparencyMode == TransparencyMode.DepthAndColor;

		internal bool spoutOutput { get => cam.settings.spoutOutput; set => cam.settings.spoutOutput = value; }
		internal bool spoutAvailable => SpoutSender.available;
		internal bool misc_orthographic { get => cam.settings.orthographic; set => cam.settings.orthographic = value; }
		internal bool multiplayer_followSpectatorPlattform { get => cam.settings.Multiplayer.followSpectatorPlattform; set => cam.settings.Multiplayer.followSpectatorPlattform = value; }
		internal bool misc_MovementScript_enableInMenu { get => cam.settings.MovementScript.enableInMenu; set => cam.settings.MovementScript.enableInMenu = value; }

		internal float viewRect_x { get => cam.settings.viewRect.x; set => cam.settings.SetViewRect(value, null, null, null); }
		internal float viewRect_y { get => cam.settings.viewRect.y; set => cam.settings.SetViewRect(null, value, null, null); }
		internal float viewRect_width { get => cam.settings.viewRect.width; set => cam.settings.SetViewRect(null, null, value, null); }
		internal float viewRect_height { get => cam.settings.viewRect.height; set => cam.settings.SetViewRect(null, null, null, value); }
	}
}
