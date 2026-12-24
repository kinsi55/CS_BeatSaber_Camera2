using Camera2.Managers;
using HarmonyLib;
using IPA.Loader;
using System.Reflection;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class HookFPFCToggle {
		internal static readonly System.Type siraController = PluginManager.GetPluginFromId("SiraUtil")?.Assembly.GetType("SiraUtil.Tools.FPFC.CameraController");
		public static Transform fpfcTransform { get; private set; }
		public static bool isInFPFC => fpfcTransform != null && fpfcTransform.gameObject.activeInHierarchy;

		[HarmonyPostfix, HarmonyPatch(typeof(FirstPersonFlyingController), nameof(FirstPersonFlyingController.OnEnable))]
		static void OnEnable(FirstPersonFlyingController __instance, bool __runOriginal) {
			if(__runOriginal)
				SetCamera(__instance._camera.transform, true);
		}

		[HarmonyPostfix, HarmonyPatch(typeof(FirstPersonFlyingController), nameof(FirstPersonFlyingController.OnDisable))]
		static void OnDisable(FirstPersonFlyingController __instance, bool __runOriginal) {
			if(__runOriginal)
				SetCamera(__instance._camera.transform, false);
		}

		internal static void SetCamera(Transform camera, bool enabled) {
			if(enabled)
				fpfcTransform = camera;
			else if(fpfcTransform == camera)
				fpfcTransform = null;
			else
				return;

			ScenesManager.ActiveSceneChanged();
		}
	}

	[HarmonyPatch]
	static class HookSiraFPFC {
		static bool Prepare() => HookFPFCToggle.siraController != null;

		static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods() {
			yield return AccessTools.Method(HookFPFCToggle.siraController, "Activate");
			yield return AccessTools.Method(HookFPFCToggle.siraController, "Deactivate");
		}

		static void Postfix(MonoBehaviour __instance, MethodBase __originalMethod, bool __runOriginal) {
			if(__runOriginal)
				HookFPFCToggle.SetCamera(__instance.transform, __originalMethod.Name == "Activate");
		}
	}
}
