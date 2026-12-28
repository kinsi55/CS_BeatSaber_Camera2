using BeatSaberMarkupLanguage.Util;
using Camera2.Behaviours;
using UnityEngine;

namespace Camera2.UI {
	// Rendering and scene changes must also work without BSML loaded.
	static class CameraUI {
		internal static Cam2 selectedCamera;
		internal static Behaviour settingsView;
		internal delegate void UpdateScenes(int setSelected = -1, bool reloadData = true);
		internal static UpdateScenes updateScenes;

		internal static void Init() {
			// Mono resolves Coordinator's BSML fields when compiling the calling method.
			static void Register() => MainMenuAwaiter.MainMenuInitializing += Coordinator.RegisterMenu;

			if(IPA.Loader.PluginManager.GetPluginFromId("BeatSaberMarkupLanguage") != null)
				Register();
		}
	}
}
