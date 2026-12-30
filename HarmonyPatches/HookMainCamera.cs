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
		public static Transform playerSpaceAdjusted => head?.parent;

		static Transform cachedSpace;
		static VRCenterAdjust cachedRoom;
		static VRCenterAdjust room {
			get {
				// Noodle can reparent the head without enabling a new MainCamera.
				var space = playerSpaceAdjusted;
				if(space == null)
					return null;
				if(space != cachedSpace) {
					cachedSpace = space;
					cachedRoom = space.GetComponentInParent<VRCenterAdjust>(true);
				}
				return cachedRoom;
			}
		}

		public static Transform playerSpace => room is VRCenterAdjust center ? center.transform.parent : playerSpaceAdjusted;
		public static bool movedByMap => room?.name == "NoodleRoomOffset";

		static void Postfix(MainCamera __instance) {
			instance = __instance;
			cachedSpace = null;
		}
	}
}
