using Camera2.Utils;
using HarmonyLib;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(LevelScenesTransitionSetupData), nameof(LevelScenesTransitionSetupData.BeforeScenesWillBeActivatedAsync))]
	static class HookLeveldata {
		public static bool is360Level = false;
		public static bool isModdedMap = false;

		static void Prefix(LevelScenesTransitionSetupData __instance) {
#if DEBUG
			Plugin.Log.Info("Got level data!");
#endif
			var key = __instance.gameplayCoreSceneSetupData.beatmapKey;
			isModdedMap = ModMapUtil.IsModdedMap(key);
			is360Level = key.characteristic.ContainsRotationEvents();
		}

		internal static void Reset() {
			is360Level = isModdedMap = false;
		}
	}
}
