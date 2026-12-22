using Camera2.Configuration;
using Camera2.Interfaces;
using Camera2.Behaviours;
using Camera2.Managers;
using Camera2.Utils;
using System.Linq;
using UnityEngine;
using static Camera2.Configuration.MovementScript;

namespace Camera2.Configuration {
	class Settings_MovementScript : CameraSubSettings {
		public string[] scriptList = new string[] { };
		public bool fromOrigin = true;
		public bool enableInMenu = false;
	}
}

namespace Camera2.Middlewares {
	class MovementScriptProcessor {
		readonly Cam2 cam;
		CameraSettings settings => cam.settings;

		public MovementScriptProcessor(Cam2 cam) {
			this.cam = cam;
		}

		static System.Random randomSource = new System.Random();

		MovementScript loadedScript = null;
		bool noMatchingScripts;
		float currentAnimationTime = 0f;


		int frameIndex = 0;

		float lastFov = 0f;
		Vector3 lastPos = Vector3.zero;
		Quaternion lastRot = Quaternion.identity;

		float lastAnimTime = 0;

		Frame targetFrame => loadedScript.frames[frameIndex];

		public void Reset() {
			noMatchingScripts = false;
			if(loadedScript == null)
				return;

			cam.transformchain.movement = Pose.identity;
			if(settings.MovementScript.fromOrigin)
				settings.ApplyPositionAndRotation();

			currentAnimationTime = 0f;
			lastAnimTime = 0;
			loadedScript = null;
			frameIndex = 0;
			lastFov = 0f;
			cam.UCamera.fieldOfView = settings.FOV;
#if DEBUG
			Plugin.Log.Info($"Resetting MovementScriptProcessor of camera {cam.name}");
#endif
		}

		public void Apply() {
			if(settings.MovementScript.scriptList.Length == 0 ||
				(!SceneUtil.isInSong && !settings.MovementScript.enableInMenu) ||
				settings.type == Configuration.CameraType.FirstPerson
			) {
				Reset();
				return;
			}

			if(loadedScript == null) {
				if(noMatchingScripts)
					return;

				var possibleScripts = settings.MovementScript.scriptList.Where(MovementScriptManager.movementScripts.ContainsKey).ToArray();

				if(possibleScripts.Length == 0) {
					noMatchingScripts = true;
					return;
				}

				var scriptToUse = possibleScripts[randomSource.Next(possibleScripts.Length)];

				loadedScript = MovementScriptManager.movementScripts[scriptToUse];

				lastFov = cam.UCamera.fieldOfView;

				Plugin.Log.Info($"Applying Movementscript {scriptToUse} for camera {cam.name}");
			}

			if(loadedScript.syncToSong && SceneUtil.isInSong) {
				/*
				 * In MP the TimeSyncController doesnt exist in the countdown phase, 
				 * so if the script is synced to the song we'll just hardlock the time
				 * at 0 if the controller doesnt exist
				 */
				currentAnimationTime = !SceneUtil.hasSongPlayer ? 0 : SceneUtil.audioTimeSyncController.songTime;
			} else {
				currentAnimationTime += Time.deltaTime;
			}

			if(settings.MovementScript.fromOrigin)
				cam.transformchain.offset = Pose.identity;

			if(currentAnimationTime > loadedScript.scriptDuration) {
				if(!loadedScript.loop)
					return;

				currentAnimationTime %= loadedScript.scriptDuration;
				lastAnimTime = currentAnimationTime;
				frameIndex = 0;
			}

			for(; ; ) {
				// Rollback logic for skipping through replays
				if(lastAnimTime > currentAnimationTime) {
					while(frameIndex > 0) {
						frameIndex--;

						if(targetFrame.startTime <= currentAnimationTime)
							break;
					}
					lastAnimTime = currentAnimationTime;
				}

				if(targetFrame.startTime > currentAnimationTime)
					break;

				if(targetFrame.transitionEndTime <= currentAnimationTime) {
					lastPos = cam.transformchain.movement.position = targetFrame.position;
					lastRot = cam.transformchain.movement.rotation = targetFrame.rotation;
					if(targetFrame.FOV > 0)
						lastFov = cam.UCamera.fieldOfView = targetFrame.FOV;
				} else if(targetFrame.startTime <= currentAnimationTime) {
					var frameProgress = (currentAnimationTime - targetFrame.startTime) / targetFrame.duration;

					if(targetFrame.transition == MoveType.Eased)
						frameProgress = Easings.EaseInOutCubic01(frameProgress);

					cam.transformchain.movement.position = Vector3.LerpUnclamped(lastPos, targetFrame.position, frameProgress);
					cam.transformchain.movement.rotation = Quaternion.LerpUnclamped(lastRot, targetFrame.rotation, frameProgress);

					if(targetFrame.FOV > 0f)
						cam.UCamera.fieldOfView = Mathf.LerpUnclamped(lastFov, targetFrame.FOV, frameProgress);

					break;
				}

				if(++frameIndex >= loadedScript.frames.Count) {
					frameIndex = 0;
					break;
				}
			}

			lastAnimTime = currentAnimationTime;
		}
	}
}