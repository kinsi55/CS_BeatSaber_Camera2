using HarmonyLib;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(MainCamera), nameof(MainCamera.OnEnable))]
	static class HookMainCamera {
		static MainCamera instance;
		public static MainCamera current => instance != null && instance.isActiveAndEnabled ? instance : null;

		// BeatLeader supplies a virtual head. ScoreSaber moves the inactive MainCamera.
		public static Transform head => HookBeatLeader.head != null ? HookBeatLeader.head
			: instance != null ? instance.transform : null;
		public static Transform playerSpace => head?.parent;

		static void Postfix(MainCamera __instance) {
			instance = __instance;
#if !DEBUG
			__instance.GetComponent<Camera>().enabled = false;
#endif
		}
	}
}
