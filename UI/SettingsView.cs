using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.Components.Settings;
using Camera2.Behaviours;
using Camera2.Configuration;
using Camera2.Managers;
using System;
using System.Linq;

namespace Camera2.UI {
	partial class SettingsView : BSMLResourceViewController {
		public override string ResourceName => "Camera2.UI.Views.camSettings.bsml";

		[UIComponent("smoothfollowTab")] Tab smoothfollowTab = null;
		[UIComponent("follow360Tab")] Tab follow360Tab = null;
		[UIComponent("viewRectTab")] internal Tab viewRectTab = null;
		[UIComponent("tabSelector")] TabSelector tabSelector = null;

		internal static Cam2 cam { get => CameraUI.selectedCamera; private set => CameraUI.selectedCamera = value; }

		readonly SceneToggle[] scenes = Enum.GetValues(typeof(SceneTypes)).Cast<SceneTypes>()
			.Select(type => new SceneToggle { type = type }).ToArray();

		class SceneToggle : NotifiableBase {
			internal SceneTypes type;
			internal bool val {
				get => ScenesManager.settings.scenes[type].Contains(cam.name);
				set {
					var cameras = ScenesManager.settings.scenes[type];
					if(!value)
						cameras.RemoveAll(name => name == cam.name);
					else if(!cameras.Contains(cam.name))
						cameras.Add(cam.name);
				}
			}

			internal void Refresh() => NotifyPropertyChanged(nameof(val));
		}

		// BSML reads the bindings before the first camera is selected.
		void Awake() => cam = CamManager.cams.Values.First();

		internal bool SetCam(Cam2 newCam) {
			if(cam == newCam)
				return false;

			if(cam != null)
				cam.settings.Save();
			ScenesManager.settings.Save();
			cam = newCam;

			ScenesManager.LoadGameScene(forceReload: true);

			CamManager.customScreen.Invalidate();
			CamManager.UpdateWorldCameraVisibility();

			if(cam == null)
				return true;

			UpdateTabs();
			NotifyPropertyChanged(string.Empty);
			foreach(var scene in scenes)
				scene.Refresh();

			return true;
		}

		[UIAction("#post-parse")]
		private void Parsed() {
			cam = null;

			// Match the width of the other setting controls.
			foreach(var x in GetComponentsInChildren<StringSetting>(true)) {
				var picker = x.transform.Find("ValuePicker/DecButton");
				picker.gameObject.SetActive(false);
				picker.parent.localScale = new UnityEngine.Vector3(1.06f, 1f, 1f);
			}
			foreach(var x in GetComponentsInChildren<DropDownListSetting>(true))
				x.transform.localScale = new UnityEngine.Vector3(1.09f, 1f, 1f);

			viewRectTab.IsVisible = false;

			Coordinator.instance.ShowSettingsForCam(CamManager.cams.Values.First());
		}

		bool firstPerson => type == CameraType.FirstPerson;
		bool positionable => type == CameraType.Positionable;
		bool smooth => firstPerson || type == CameraType.Follower;
		bool notFollower => type != CameraType.Follower;
		bool canPosition => cam.settings.canPosition;
		bool supportsMovementScript => cam.settings.supportsMovementScript;

		void UpdateTabs() {
			if(tabSelector == null) return;

			smoothfollowTab.IsVisible = smooth;
			follow360Tab.IsVisible = positionable;
			// Setup resets both the selected button and the visible tab to General.
			tabSelector.Setup();
		}

		internal string camName {
			get => cam.name;
			set {
				if(CamManager.RenameCamera(cam, value))
					Coordinator.instance.camList.list.TableView.ReloadData();
				NotifyPropertyChanged(nameof(camName));
			}
		}
		internal CameraType type {
			get => cam.settings.type;
			set {
				if(value == CameraType.FirstPerson)
					cam.settings.targetPos = UnityEngine.Vector3.zero;
				else if(!cam.settings.canPosition)
					cam.settings.targetPos = new UnityEngine.Vector3(0, 1.5f, 1f);

				cam.settings.targetRot = UnityEngine.Vector3.zero;
				cam.settings.type = value;
				UpdateTabs();
				NotifyPropertyChanged(string.Empty);
			}
		}

		[UIAction("CopyFromLiv")]
		void CopyFromLiv() {
			var source = LivStaticWrapper.isActive ? LivStaticWrapper.GetExternalCamera() : null;
			if(!source) {
				Plugin.Log.Warn("Start LIV capture before copying its camera.");
				return;
			}

			var t = source.transform;
			var offset = cam.transformchain.ToOffset(new UnityEngine.Pose(t.position, t.rotation));
			cam.settings.targetPos = offset.position;
			cam.settings.targetRot = offset.rotation.eulerAngles;
			cam.settings.FOV = source.fieldOfView;
			cam.settings.ApplyPositionAndRotation();
			cam.settings.Save();
			NotifyPropertyChanged(nameof(FOV));
		}
	}
}
