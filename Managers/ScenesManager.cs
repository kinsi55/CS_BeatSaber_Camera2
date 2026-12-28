using Camera2.Configuration;
using Camera2.HarmonyPatches;
using Camera2.SDK;
using Camera2.Utils;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Camera2.Managers {

#if DEBUG
	public
#endif
	static class ScenesManager {
		internal static ScenesSettings settings { get; private set; } = new ScenesSettings();

		// Kind of a hack not having it start off Menu but else the first menu load will not apply..
		internal static SceneTypes? loadedScene { get; private set; } = null;
		internal static bool isOnCustomScene = false;

		public static readonly HashSet<string> menuSceneNames = new HashSet<string>() { "MainMenu", "MenuViewCore", "MenuCore", "MenuViewControllers" };
		public static readonly HashSet<string> disabledSceneNames = new HashSet<string>() { "PCInit", "BeatmapEditor3D", "BeatmapLevelEditorWorldUi" };

		public static void LoadSettings() {
			if(!settings.Load())
				return;

			UI.Coordinator.scenesSwitchUI.Update();
			LoadGameScene(forceReload: true);
		}

		public static void ActiveSceneChanged(string sceneName = null) {
			if(SceneUtil.currentScene == null)
				return;

			if(sceneName == null)
				sceneName = SceneUtil.currentScene.name;

			if(CamManager.customScreen == null)
				return;

			if(!settings.autoswitchFromCustom && isOnCustomScene)
				return;

#if DEBUG
			Plugin.Log.Info($"ActiveSceneChanged({sceneName}) - Current loadedScene: {loadedScene}");
#endif

			SharedCoroutineStarter.instance.StartCoroutine(LoadGameSceneNextFrame(sceneName));
		}

		static IEnumerator LoadGameSceneNextFrame(string sceneName = null) {
			yield return null;
			// SiraUtil resets targetFrameRate after disabling FPFC.
			GlobalFPSCap.ApplyFPSCap();
			LoadGameScene(sceneName);
		}

		public static void LoadGameScene(string sceneName = null, bool forceReload = false) {
			if(sceneName == null)
				sceneName = SceneUtil.currentScene.name;

			if(sceneName == "EmptyTransition" || sceneName == "ShaderWarmup")
				return;

			if(!disabledSceneNames.Contains(sceneName)) {
				List<SceneTypes> toLookup = new List<SceneTypes>(2) { SceneTypes.Menu };

				if(menuSceneNames.Contains(sceneName)) {
					if(SceneUtil.isInMultiplayer)
						toLookup.Insert(0, SceneTypes.MultiplayerMenu);
				} else if(sceneName == "GameCore") {
					toLookup.Insert(0, SceneTypes.Playing);

					if(HookLeveldata.isModdedMap) {
						toLookup.Insert(0, SceneTypes.PlayingModmap);
					} else if(HookLeveldata.is360Level) {
						toLookup.Insert(0, SceneTypes.Playing360);
					}

					if(ReplaySources.sources.Any(x => x.isInReplay)) {
						toLookup.Insert(0, SceneTypes.Replay);
					} else if(SceneUtil.isInMultiplayer) {
						toLookup.Insert(0, SceneTypes.PlayingMulti);

						if(HookMultiplayerSpectatorController.instance != null)
							toLookup.Insert(0, SceneTypes.SpectatingMulti);
					}
				}

				if(HookFPFCToggle.isInFPFC)
					toLookup.Insert(0, SceneTypes.FPFC);

#if DEBUG
			Plugin.Log.Info($"LoadGameScene -> {string.Join(", ", toLookup)}");
#endif
				SwitchToScene(FindSceneToUse(toLookup), forceReload);
			} else {
				SwitchToCamlist(null);
				loadedScene = null;
			}
		}

		public static void SwitchToScene(SceneTypes scene, bool forceReload = false) {
			if(!settings.scenes.TryGetValue(scene, out var cameras))
				return;

#if DEBUG
			Plugin.Log.Info($"Switching to scene {scene}");
			Plugin.Log.Info($"Cameras: {string.Join(", ", cameras)}");
#endif
			if(loadedScene == scene && !forceReload && !isOnCustomScene)
				return;

			loadedScene = scene;

			SwitchToCamlist(cameras);
			isOnCustomScene = false;
			UI.Coordinator.scenesSwitchUI.Update(0, false);
		}

		public static void SwitchToCustomScene(string name) {
			if(!settings.customScenes.TryGetValue(name, out var s))
				return;

			if(!s.Any(CamManager.cams.ContainsKey))
				return;

			isOnCustomScene = true;

			SwitchToCamlist(s);
		}

		// An empty list shows all cameras. A disabled scene passes null.
		// Vivify's Harmony patch binds to the parameter name.
		static void SwitchToCamlist(List<string> cams) {
			foreach(var cam in CamManager.cams.Values)
				cam.gameObject.SetActive(cams?.Count == 0 || cams?.Contains(cam.name) == true || UI.SettingsView.cam == cam);
		}

		private static SceneTypes FindSceneToUse(IEnumerable<SceneTypes> types) {
			if(settings.scenes.Count == 0)
				return SceneTypes.Menu;

			foreach(var type in types) {
				if(settings.scenes[type].Any(CamManager.cams.ContainsKey))
					return type;
			}
			return SceneTypes.Menu;
		}
	}
}
