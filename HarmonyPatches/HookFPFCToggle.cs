using Camera2.Managers;
using HarmonyLib;
using IPA.Loader;
using IPA.Utilities;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class HookFPFCToggle {
		public static Transform fpfcTransform { get; private set; }
		public static bool isInFPFC => fpfcTransform != null && fpfcTransform.gameObject.activeInHierarchy;

		[HarmonyTargetMethods]
		static IEnumerable<MethodBase> TargetMethods() {
			yield return AccessTools.Method(typeof(FirstPersonFlyingController), "OnEnable");
			yield return AccessTools.Method(typeof(FirstPersonFlyingController), "OnDisable");

			var sira = PluginManager.GetPluginFromId("SiraUtil")?.Assembly.GetType("SiraUtil.Tools.FPFC.SimpleCameraController");
			if(sira != null) {
				yield return AccessTools.Method(sira, "OnEnable");
				yield return AccessTools.Method(sira, "OnDisable");
			}
		}

		static void Postfix(MonoBehaviour __instance, MethodBase __originalMethod, bool __runOriginal) {
			// SiraUtil suppresses the game's FPFC callbacks when it takes control.
			if(!__runOriginal)
				return;

			var camera = __instance is FirstPersonFlyingController game ? game.GetField<Camera, FirstPersonFlyingController>("_camera").transform : __instance.transform;
			if(__originalMethod.Name == "OnEnable")
				fpfcTransform = camera;
			else if(fpfcTransform == camera)
				fpfcTransform = null;
			else
				return;

			ScenesManager.ActiveSceneChanged();
		}
	}
}
