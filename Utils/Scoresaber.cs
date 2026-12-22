using Camera2.HarmonyPatches;
using Camera2.SDK;
using System.Reflection;
using UnityEngine;

namespace Camera2.Utils {
	public static class ScoresaberUtil {
		static MethodBase ScoreSaber_playbackEnabled;

		public static bool Reflect() {
			return (ScoreSaber_playbackEnabled =
				IPA.Loader.PluginManager.GetPluginFromId("ScoreSaber")?
				.Assembly.GetType("ScoreSaber.Core.ReplaySystem.HarmonyPatches.PatchHandleHMDUnmounted")?
				.GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic)) != null;
		}

		public static bool isInReplay { get; internal set; }
		public static Camera replayCamera { get; private set; }

		public static Transform spectateParent { get; private set; }

		public static bool IsInReplay() {
			try {
				return ScoreSaber_playbackEnabled != null && !(bool)ScoreSaber_playbackEnabled.Invoke(null, null);
			} catch { }
			return false;
		}

		public static void UpdateIsInReplay() {
			isInReplay = IsInReplay();
			replayCamera = isInReplay ? GameObject.Find("LocalPlayerGameCore/Recorder/RecorderCamera")?.GetComponent<Camera>() : null;
			var spectator = replayCamera ? GameObject.Find("RecorderCamera(Clone)")?.GetComponent<Camera>() : null;
			spectateParent = spectator ? spectator.transform.parent : null;

			if(spectator) {
				// ScoreSaber needs the recorder enabled, but other mods expect Camera.main to be the spectator.
				replayCamera.tag = "Untagged";
				spectator.tag = "MainCamera";
				if(GlobalFPSCap.GetActiveVrDevice() == null)
					spectator.enabled = false;
			}
#if DEBUG
			Plugin.Log.Info($"UpdateIsInReplay() -> isInReplay: {isInReplay}, replayCamera: {replayCamera}");
#endif
		}


		public class SSReplaySource : ReplaySources.ISource {
			public string name => "ScoreSaber";

			public bool isInReplay => ScoresaberUtil.isInReplay;

			public Vector3 localHeadPosition => replayCamera == null ? Vector3.zero : replayCamera.transform.localPosition;

			public Quaternion localHeadRotation => replayCamera == null ? Quaternion.identity : replayCamera.transform.localRotation;
		}
	}
}
