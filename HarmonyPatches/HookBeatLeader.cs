using HarmonyLib;
using IPA.Loader;
using System.Reflection;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class HookBeatLeader {
		// BeatLeader supplies local head poses through ReplaySources. Its head
		// transform also gives us the live parent used by Noodle Extensions.
		public static Transform head { get; private set; }

		static readonly MethodInfo setter = PluginManager.GetPluginFromId("BeatLeader")?.Assembly
			.GetType("BeatLeader.Interop.Cam2Interop")?.GetMethod("set_HeadTransform");

		static bool Prepare() => setter != null;
		static MethodBase TargetMethod() => setter;

		// BeatLeader sets this on player changes and clears it on replay exit.
		static void Postfix(Transform __0) => head = __0;
	}
}
