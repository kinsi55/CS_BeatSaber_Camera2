using Camera2.Managers;
using HarmonyLib;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(SmoothCameraController), nameof(SmoothCameraController.ActivateSmoothCameraIfNeeded))]
	static class InitOnMainAvailable {
		static bool initialized;

		static void Postfix() {
			if(!initialized) {
				initialized = true;
				CamManager.Init();
				return;
			}

			foreach(var cam in CamManager.cams.Values)
				cam.UpdateDepthTextureActive();
		}
	}
}
