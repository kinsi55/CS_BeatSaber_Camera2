using HarmonyLib;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(MainCamera), nameof(MainCamera.OnEnable))]
	static class HookMainCamera {
		static MainCamera instance;
		public static MainCamera current => instance != null && instance.isActiveAndEnabled ? instance : null;

		// ScoreSaber moves the inactive MainCamera.
		public static Transform head => instance != null ? instance.transform : null;
		public static Transform playerSpace => head?.parent;

		static void Postfix(MainCamera __instance) {
			instance = __instance;
			__instance.camera.cullingMask |= (int)Utils.VisibilityMasks.WallTextures;
		}
	}
}
