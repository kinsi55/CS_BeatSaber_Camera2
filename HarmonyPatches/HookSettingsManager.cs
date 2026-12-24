using Camera2.Managers;
using HarmonyLib;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(DepthTextureController), nameof(DepthTextureController.Init))]
	static class HookSettingsManager {
		public static bool useDepthTexture { get; private set; }
		static void Postfix(SettingsManager settingsManager) {
			var quality = settingsManager.settings.quality;
			useDepthTexture = quality.smokeGraphics || quality.screenDisplacementEffects;
			foreach(var cam in CamManager.cams.Values)
				cam.UpdateDepthTextureActive();
		}
	}
}
