using HarmonyLib;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(MainCamera), nameof(MainCamera.OnEnable))]
	static class HookMainCamera {
		static MainCamera instance;
		public static MainCamera current => instance != null && instance.isActiveAndEnabled ? instance : null;
		public static Transform playerSpace => current?.transform.parent;

		static void Postfix(MainCamera __instance) {
			instance = __instance;
#if !DEBUG
			__instance.GetComponent<Camera>().enabled = false;
#endif
		}
	}
}
