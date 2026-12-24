using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class GlobalFPSCap {
		static UnityXRSystemState xr;

		[HarmonyPostfix, HarmonyPatch(typeof(UnityXRSystemState), nameof(UnityXRSystemState.Start))]
		static void WatchHeadset(UnityXRSystemState __instance) {
			xr = __instance;
			xr.AddListener(_ => ApplyFPSCap());
			ApplyFPSCap();
		}

		public static XRDisplaySubsystem GetActiveVrDevice() {
			var display = XRSubsystemHelper.GetCurrentDisplaySubsystem();
			return display != null && display.running ? display : null;
		}

		[HarmonyPostfix, HarmonyPatch(typeof(SettingsApplicatorSO), nameof(SettingsApplicatorSO.ApplyGraphicSettings))]
		public static void ApplyFPSCap() {
			var display = GetActiveVrDevice();
			bool inVR = display != null && (xr == null || xr.hasHmdMounted);

			QualitySettings.vSyncCount = inVR ? 0 : 1;
			Application.targetFrameRate = inVR ? -1 : Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
		}
	}
}
