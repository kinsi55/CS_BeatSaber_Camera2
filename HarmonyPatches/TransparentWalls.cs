using Camera2.Utils;
using HarmonyLib;
using UnityEngine;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch]
	static class TransparentWalls {
		const int DisplacedWalls = 1 << (int)VisibilityLayers.DisplacedWallTextures;

		[HarmonyPrefix, HarmonyPatch(typeof(ScreenDisplacementEffectRendererFeature), nameof(ScreenDisplacementEffectRendererFeature.Create))]
		static void IncludeWallLayer(ScreenDisplacementEffectRendererFeature __instance) {
			__instance.effectLayerMask |= DisplacedWalls;
		}

		[HarmonyPostfix, HarmonyPatch(typeof(ObstacleController), nameof(ObstacleController.InitGraphics))]
		static void SeparateWallLayers(GameObject[] ____layerSwitch) {
			// Follow the game's material choice without hiding shockwaves on ScreenDisplacement.
			foreach(var obj in ____layerSwitch)
				obj.layer = obj.layer == ObstacleController.Layers.screenDisplacement
					? (int)VisibilityLayers.DisplacedWallTextures
					: (int)VisibilityLayers.WallTextures;
		}
	}
}
