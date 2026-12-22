using HarmonyLib;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class GlobalFPSCap {
		static UnityXRHelper oculus;

		[HarmonyPostfix, HarmonyPatch(typeof(UnityXRHelper), nameof(UnityXRHelper.Start))]
		static void WatchOculus(UnityXRHelper __instance) {
			if(GetActiveVrDevice()?.SubsystemDescriptor.id != "oculus display")
				return;

			// Oculus keeps reporting a refresh rate even when the headset is off.
			oculus = __instance;
			oculus.hmdMountedEvent += ApplyFPSCap;
			oculus.hmdUnmountedEvent += ApplyFPSCap;
			ApplyFPSCap();
		}

		public static XRDisplaySubsystem GetActiveVrDevice() {
			var displays = new List<XRDisplaySubsystem>();
			SubsystemManager.GetInstances(displays);
			return displays.Find(display => display.running);
		}

		[HarmonyPostfix, HarmonyPatch(typeof(SettingsApplicatorSO), nameof(SettingsApplicatorSO.ApplyGraphicSettings))]
		public static void ApplyFPSCap() {
			var display = GetActiveVrDevice();
			bool inVR = display != null && (oculus != null
				? oculus.hasInputFocus
				: display.TryGetDisplayRefreshRate(out var rate) && rate > 0);

			QualitySettings.vSyncCount = inVR ? 0 : 1;
			Application.targetFrameRate = inVR ? -1 : Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
		}
	}
}
