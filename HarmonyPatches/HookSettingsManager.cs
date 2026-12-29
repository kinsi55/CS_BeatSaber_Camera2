using Camera2.Managers;
using HarmonyLib;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class HookSettingsManager {
		public static bool useDepthTexture { get; private set; }

		[HarmonyPostfix, HarmonyPatch(typeof(StandaloneSettingsApplicatorSO), nameof(StandaloneSettingsApplicatorSO.ApplyWindowSettings))]
		static void ApplyWindowSettings(in BeatSaber.Settings.WindowSettings settings) {
			if(!settings.fullscreen)
				return;

			// UUM-119452: Windows can restore native resolution after a loading stall.
			// https://issuetracker.unity.com/issues/15366/player-display-resolution-changes-to-the-native-resolution-of-the-monitor-when-player-becomes-unresponsive
			var display = UnityEngine.Screen.mainWindowDisplayInfo;
			var size = settings.resolution;
			if(size.x <= display.width && size.y <= display.height && (size.x < display.width || size.y < display.height))
				Utils.WinAPI.DisableProcessWindowsGhosting();
		}

		[HarmonyPostfix, HarmonyPatch(typeof(DepthTextureController), nameof(DepthTextureController.Init))]
		static void UpdateDepthTexture(SettingsManager settingsManager) {
			var quality = settingsManager.settings.quality;
			useDepthTexture = quality.smokeGraphics || quality.screenDisplacementEffects;
			foreach(var cam in CamManager.cams.Values)
				cam.UpdateDepthTextureActive();
		}
	}
}
