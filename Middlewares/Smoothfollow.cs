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
		public bool ShouldSerializefollowReplayPosition() => settings.type != CameraType.Follower;
		public bool ShouldSerializepivotingOffset() => settings.type != CameraType.Follower;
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
		CameraType lastType;
		Pose smoothed = Pose.identity;

		public void Reset() => lastSource = null;

		bool ignorePlatform => !settings.Multiplayer.followSpectatorPlattform && HookMultiplayerSpectatorController.instance != null;

		public bool TryGetPose(out Pose result, out Transform space) {
			space = null;
			result = Pose.identity;
			if(settings.type == CameraType.Positionable) {
				Reset();
				if(!ignorePlatform && (settings.ModmapExtensions.moveWithMap || !HookMainCamera.movedByMap))
					space = HookMainCamera.playerSpace;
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

			bool follower = settings.type == CameraType.Follower;
			if(!follower && HookFPFCToggle.isInFPFC) {
				Reset();
				HookFPFCToggle.fpfcTransform.GetPositionAndRotation(out result.position, out result.rotation);
				return true;
			}

			space = settings.type == CameraType.FirstPerson ? HookMainCamera.playerSpaceAdjusted : HookMainCamera.playerSpace;
			if(follower || settings.Smoothfollow.followReplayPosition) {
				foreach(var replay in ReplaySources.sources) {
					if(!replay.isInReplay || (follower && replay.name != "BeatLeaderReplayer"))
						continue;

					result = new Pose(replay.localHeadPosition, replay.localHeadRotation);
					if(ignorePlatform)
						space = null;
					else if(follower && HookMainCamera.playerSpaceAdjusted is Transform tracking)
						result.position = tracking.TransformPoint(result.position);
					result = Smooth(result, replay, space);
					return true;
				}
			}

			var head = follower ? HookMainCamera.head : HookMainCamera.current?.transform;
			if(head == null) {
				Reset();
				return false;
			}

			if(follower)
				result.position = head.position;
			else {
				if(ignorePlatform)
					space = null;
				head.GetLocalPositionAndRotation(out result.position, out result.rotation);
			}
			result = Smooth(result, head, space);
			return true;
		}

		Pose Smooth(Pose pose, object source, Transform space = null) {
			bool reset = source != lastSource || space != lastSpace || lastScene != SceneUtil.currentScene || lastType != settings.type;
			if(reset) {
				lastType = settings.type;
				lastScene = SceneUtil.currentScene;
				lastSource = source;
				lastSpace = space;
			}

			// Follower targets are world positions. Smooth and aim in platform space.
			if(settings.type == CameraType.Follower && space != null)
				pose.position = space.InverseTransformPoint(pose.position);

			var limits = settings.Smoothfollow.limits;
			pose.position.x = Mathf.Clamp(pose.position.x, limits.pos_x_min, limits.pos_x_max);
			pose.position.y = Mathf.Clamp(pose.position.y, limits.pos_y_min, limits.pos_y_max);
			pose.position.z = Mathf.Clamp(pose.position.z, limits.pos_z_min, limits.pos_z_max);
			if(!reset)
				pose.position = Vector3.Lerp(smoothed.position, pose.position, Time.deltaTime * settings.Smoothfollow.position);
			smoothed.position = pose.position;

			if(settings.type == CameraType.Follower) {
				pose.position = settings.effectivePosition;
				var direction = smoothed.position - pose.position;
				pose.rotation = direction == Vector3.zero ? smoothed.rotation : Quaternion.LookRotation(direction);
			}

			ApplyRotationLimits(ref pose);
			if(!reset)
				pose.rotation = Quaternion.Slerp(smoothed.rotation, pose.rotation, Time.deltaTime * settings.Smoothfollow.rotation);
			smoothed.rotation = pose.rotation;

			return pose;
		}

		static float ClampAngle(float angle, float from, float to) {
			return angle > 180f ? Math.Max(angle, 360 + from) : Math.Min(angle, to);
		}

		void ApplyRotationLimits(ref Pose pose) {
			var limits = settings.Smoothfollow.limits;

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
