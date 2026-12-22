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

		static readonly System.Random randomSource = new System.Random();

		MovementScript loadedScript;
		bool noMatchingScripts;
		float elapsed, initialFOV;
		int frameIndex;

		public bool fromOrigin => loadedScript != null && settings.MovementScript.fromOrigin;

		public void Reset() {
			noMatchingScripts = false;
			if(loadedScript == null)
				return;

			cam.transformchain.movement = Pose.identity;
			elapsed = 0;
			frameIndex = 0;
			loadedScript = null;
			cam.UCamera.fieldOfView = settings.effectiveFOV;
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

				initialFOV = cam.UCamera.fieldOfView;

				Plugin.Log.Info($"Applying Movementscript {scriptToUse} for camera {cam.name}");
			}

			// Multiplayer has no song clock during the countdown.
			if(loadedScript.syncToSong && SceneUtil.isInSong)
				elapsed = SceneUtil.hasSongPlayer ? SceneUtil.audioTimeSyncController.songTime : 0;
			else
				elapsed += Time.deltaTime;

			var time = elapsed;
			bool looped = time > loadedScript.scriptDuration;
			if(looped) {
				if(!loadedScript.loop || loadedScript.scriptDuration == 0)
					return;
				time %= loadedScript.scriptDuration;
			}

			var frames = loadedScript.frames;
			while(frameIndex > 0 && frames[frameIndex].startTime > time)
				frameIndex--;
			while(frameIndex + 1 < frames.Count && frames[frameIndex + 1].startTime <= time)
				frameIndex++;

			var frame = frames[frameIndex];
			if(time < frame.startTime)
				return;

			// A repeated script starts at the last pose and carries over the last explicit FOV.
			var fov = frame.startFOV;
			if(fov == 0)
				fov = looped && loadedScript.finalFOV > 0 ? loadedScript.finalFOV : initialFOV;

			if(time >= frame.transitionEndTime) {
				cam.transformchain.movement = new Pose(frame.position, frame.rotation);
				if(frame.FOV > 0)
					fov = frame.FOV;
			} else {
				var start = frame.startPose;
				if(looped && frameIndex == 0) {
					var last = frames[frames.Count - 1];
					start = new Pose(last.position, last.rotation);
				}

				var t = (time - frame.startTime) / frame.duration;
				if(frame.transition == MoveType.Eased)
					t = Easings.EaseInOutCubic01(t);

				cam.transformchain.movement = new Pose(
					Vector3.LerpUnclamped(start.position, frame.position, t),
					Quaternion.LerpUnclamped(start.rotation, frame.rotation, t));
				if(frame.FOV > 0)
					fov = Mathf.LerpUnclamped(fov, frame.FOV, t);
			}

			if(loadedScript.finalFOV > 0)
				cam.UCamera.fieldOfView = fov;
		}
	}
}
