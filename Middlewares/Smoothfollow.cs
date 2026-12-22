using System;
using Camera2.HarmonyPatches;
using Camera2.Interfaces;
using CameraType = Camera2.Configuration.CameraType;
using Camera2.SDK;
using Camera2.Utils;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Camera2.Configuration {
	class Settings_Smoothfollow : CameraSubSettings {
		public float position = 10f;
		public float rotation = 4f;

		public bool followReplayPosition = true;

		private bool _pivotingOffset = true;
		[JsonProperty("pivotingOffset")]
		public bool pivotingOffset {
			get { return _pivotingOffset; }
			set {
				if(value == _pivotingOffset)
					return;

				_pivotingOffset = value;

				if(settings.isLoaded)
					settings.ApplyPositionAndRotation();
			}
		}

		public CameraBoundsConfig limits = new CameraBoundsConfig();

		// TODO: Yeet this at some point
		bool forceUpright { get => false; set => limits.rot_z_min = limits.rot_z_min = 0; }
		public bool ShouldSerializeforceUpright() => false;

		public string targetParent = "";

		public bool ShouldSerializetargetParent() => settings.type == CameraType.Attached;
	}
}

namespace Camera2.Middlewares {
	class Smoothfollow {
		readonly Configuration.CameraSettings settings;

		public Smoothfollow(Configuration.CameraSettings settings) {
			this.settings = settings;
		}

		Scene lastScene;
		object lastSource;
		Transform lastSpace;
		Transform attached;
		string attachedName;
		Pose smoothed;

		public void Reset() => lastSource = null;

		Transform PlayerSpace() {
			if(!settings.Multiplayer.followSpectatorPlattform && HookMultiplayerSpectatorController.instance != null)
				return null;

			return HookBeatLeader.head != null ? HookBeatLeader.head.parent : HookMainCamera.playerSpace;
		}

		public bool TryGetPose(out Pose result) {
			result = Pose.identity;
			if(settings.type == CameraType.Positionable) {
				Reset();
				var space = PlayerSpace();
				if(space == null || (!settings.ModmapExtensions.moveWithMap && space.name == "NoodleRoomOffset"))
					return true;

				space.GetPositionAndRotation(out result.position, out result.rotation);
				return true;
			}

			if(settings.type == CameraType.Attached) {
				var name = settings.Smoothfollow.targetParent;
				if(attachedName != name || attached == null || !attached.gameObject.activeInHierarchy) {
					attachedName = name;
					attached = GameObject.Find(name)?.transform;
				}

				if(attached == null)
					return false;

				attached.GetPositionAndRotation(out result.position, out result.rotation);
				result = Smooth(result, attached);
				return true;
			}

			if(HookFPFCToggle.isInFPFC) {
				Reset();
				HookFPFCToggle.fpfcTransform.GetPositionAndRotation(out result.position, out result.rotation);
				return true;
			}

			if(settings.Smoothfollow.followReplayPosition) {
				foreach(var replay in ReplaySources.sources) {
					if(!replay.isInReplay)
						continue;

					// BeatLeader's SDK getters box both values via reflection.
					if(HookBeatLeader.head != null && replay.name == "BeatLeaderReplayer")
						HookBeatLeader.head.GetLocalPositionAndRotation(out result.position, out result.rotation);
					else
						result = new Pose(replay.localHeadPosition, replay.localHeadRotation);

					result = Smooth(result, replay, PlayerSpace());
					return true;
				}
			}

			var head = HookMainCamera.current?.transform;
			if(head == null) {
				Reset();
				return false;
			}

			head.GetLocalPositionAndRotation(out result.position, out result.rotation);
			result = Smooth(result, head, PlayerSpace());
			return true;
		}

		Pose Smooth(Pose pose, object source, Transform space = null) {
			ApplyLimits(ref pose);

			if(source != lastSource || space != lastSpace || lastScene != SceneUtil.currentScene) {
				smoothed = pose;
				lastScene = SceneUtil.currentScene;
				lastSource = source;
				lastSpace = space;
			} else {
				smoothed.position = Vector3.Lerp(smoothed.position, pose.position, Time.deltaTime * settings.Smoothfollow.position);
				smoothed.rotation = Quaternion.Slerp(smoothed.rotation, pose.rotation, Time.deltaTime * settings.Smoothfollow.rotation);
			}

			// Only smooth head motion. Platform and map movement apply immediately.
			return space == null ? smoothed : smoothed.GetTransformedBy(space);
		}

		static float ClampAngle(float angle, float from, float to) {
			return angle > 180f ? Math.Max(angle, 360 + from) : Math.Min(angle, to);
		}

		void ApplyLimits(ref Pose pose) {
			var limits = settings.Smoothfollow.limits;
			pose.position.x = Mathf.Clamp(pose.position.x, limits.pos_x_min, limits.pos_x_max);
			pose.position.y = Mathf.Clamp(pose.position.y, limits.pos_y_min, limits.pos_y_max);
			pose.position.z = Mathf.Clamp(pose.position.z, limits.pos_z_min, limits.pos_z_max);

			if(float.IsNegativeInfinity(limits.rot_x_min) && float.IsPositiveInfinity(limits.rot_x_max) &&
				float.IsNegativeInfinity(limits.rot_y_min) && float.IsPositiveInfinity(limits.rot_y_max) &&
				float.IsNegativeInfinity(limits.rot_z_min) && float.IsPositiveInfinity(limits.rot_z_max))
				return;

			var angles = pose.rotation.eulerAngles;
			pose.rotation = Quaternion.Euler(
				ClampAngle(angles.x, limits.rot_x_min, limits.rot_x_max),
				ClampAngle(angles.y, limits.rot_y_min, limits.rot_y_max),
				ClampAngle(angles.z, limits.rot_z_min, limits.rot_z_max));
		}
	}
}
