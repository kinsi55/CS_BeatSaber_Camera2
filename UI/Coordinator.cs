using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.MenuButtons;
using Camera2.Behaviours;
using Camera2.Managers;
using HMUI;
using System;
using System.Linq;

namespace Camera2.UI {
	class Coordinator : FlowCoordinator {
		internal static Coordinator instance { get; private set; }

		internal static void RegisterMenu() {
			MenuButtons.Instance.RegisterButton(new MenuButton("Camera2", "This is a Camera plugin 2 4Head", ShowFlow, true));

			var scenesSwitchUI = new CustomScenesSwitchUI();
			CameraUI.updateScenes = scenesSwitchUI.Update;
			GameplaySetup.Instance.AddTab("Camera2", "Camera2.UI.Views.customScenesList.bsml", scenesSwitchUI);
		}

		private static void ShowFlow() {
			if(instance == null)
				instance = BeatSaberUI.CreateFlowCoordinator<Coordinator>();
			BeatSaberUI.MainFlowCoordinator.PresentFlowCoordinator(instance);
		}

		internal SettingsView settingsView;
		internal CamList camList;
		PreviewView previewView;

		public void Awake() {
			camList = BeatSaberUI.CreateViewController<CamList>();
			settingsView = BeatSaberUI.CreateViewController<SettingsView>();
			CameraUI.settingsView = settingsView;
			previewView = BeatSaberUI.CreateViewController<PreviewView>();
		}

		public void ShowSettingsForCam(Cam2 cam, bool reselect = false) {
			SetTitle($"Camera2 | {cam.name}");

			if(!settingsView.SetCam(cam) && !reselect)
				return;

			camList.Select(cam);
		}

		protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
			try {
				if(!firstActivation) {
					if(camList != null)
						camList.UpdateCamListUI();
					ShowSettingsForCam(CamManager.cams.Values.First());
					return;
				}

				showBackButton = true;

				ProvideInitialViewControllers(settingsView, camList, null, previewView);
			} catch(Exception ex) {
				Plugin.Log.Error(ex);
			}
		}

		protected override void BackButtonWasPressed(ViewController topViewController) {
			settingsView.SetCam(null);
			BeatSaberUI.MainFlowCoordinator.DismissFlowCoordinator(this, null, ViewController.AnimationDirection.Horizontal);
		}
	}
}
