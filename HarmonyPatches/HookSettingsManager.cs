using Camera2.Managers;
using HarmonyLib;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(DepthTextureController), nameof(DepthTextureController.Init))]
	static class HookSettingsManager {
		public static bool useDepthTexture { get; private set; }
		static void Postfix(SettingsManager settingsManager) {
			useDepthTexture = settingsManager.settings.quality.smokeGraphics;
			foreach(var cam in CamManager.cams.Values)
				cam.UpdateDepthTextureActive();
		}
	}
}
