using Camera2.Managers;
using HarmonyLib;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(Canvas), nameof(Canvas.BeginRenderExtraOverlays))]
	static class HookDesktopOverlays {
		static void Prefix(int displayIndex) {
			var viewport = CamManager.customScreen;
			if(displayIndex == 0 && viewport != null && viewport.isActiveAndEnabled)
				viewport.Present();
		}
	}
}
