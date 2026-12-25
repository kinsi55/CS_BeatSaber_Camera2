
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Components;
using BeatSaberMarkupLanguage.Components.Settings;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.MenuButtons;
using BeatSaberMarkupLanguage.ViewControllers;
using Camera2.Behaviours;
using Camera2.Configuration;
using Camera2.Managers;
using HarmonyLib;
using HMUI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine.UI;

namespace Camera2.UI {
	// Theres a reason this is called Spaghetti UI, I will definitely maybe possibly make this not spaghetti one day.

	class SpaghettiUI {
		private static Coordinator _flow;
		internal static CustomScenesSwitchUI scenesSwitchUI = new CustomScenesSwitchUI();

		public static void Init() {
			MenuButtons.Instance.RegisterButton(new MenuButton("Camera2", "This is a Camera plugin 2 4Head", ShowFlow, true));

			GameplaySetup.Instance.AddTab("Camera2", "Camera2.UI.Views.customScenesList.bsml", scenesSwitchUI);
		}

		private static void ShowFlow() {
			if(_flow == null)
				_flow = BeatSaberUI.CreateFlowCoordinator<Coordinator>();
			BeatSaberUI.MainFlowCoordinator.PresentFlowCoordinator(_flow);
		}
	}

	class PreviewView : BSMLResourceViewController {
		public override string ResourceName => "Camera2.UI.Views.camPreview.bsml";
		[UIComponent("previewImage")] public RawImage image = null;

		[UIAction("#post-parse")]
		private void Parsed() {
			image.transform.localEulerAngles = new UnityEngine.Vector3(180f, 0, 0);
			OnEnable();
		}
		UnityEngine.RenderTexture renderTexture;

		void OnEnable() {
			if(image == null)
				return;

			renderTexture = new UnityEngine.RenderTexture(UnityEngine.Screen.width, UnityEngine.Screen.height, 0);

			image.texture = renderTexture;

			var imageTransform = image.transform;
			imageTransform.localPosition = new UnityEngine.Vector3(0, 0, -3.7f);
			imageTransform.localEulerAngles = new UnityEngine.Vector3(10, 180, 180);

			StartCoroutine(DoTheFunny());
		}

		void OnDisable() {
			if(image)
				image.texture = null;

			if(renderTexture != null) {
				renderTexture.Release();
				renderTexture = null;
			}
		}

		IEnumerator DoTheFunny() {
			while(isActiveAndEnabled) {
				yield return new UnityEngine.WaitForEndOfFrame();
				if(renderTexture)
					UnityEngine.ScreenCapture.CaptureScreenshotIntoRenderTexture(renderTexture);
				yield return null;
				yield return null;
			}
		}
	}

	class SettingsView : BSMLResourceViewController, INotifyPropertyChanged {
		public override string ResourceName => "Camera2.UI.Views.camSettings.bsml";

		[UIComponent("zOffsetSlider")] SliderSetting zOffsetSlider = null;
		[UIComponent("xRotationSlider")] SliderSetting xRotationSlider = null;
		[UIComponent("pivotingOffsetToggle")] ToggleSetting pivotingOffsetToggle = null;
		[UIComponent("followReplayToggle")] ToggleSetting followReplayToggle = null;
		[UIComponent("spectatorToggle")] ToggleSetting spectatorToggle = null;
		[UIComponent("movementScriptToggle")] ToggleSetting movementScriptToggle = null;
		[UIComponent("copyFromLivButton")] NoTransitionsButton copyFromLivButton = null;
		[UIComponent("previewSizeSlider")] SliderSetting previewSizeSlider = null;
		[UIComponent("modmapExt_moveWithMapCheckbox")] ToggleSetting modmapExt_moveWithMapSlider = null;
		[UIComponent("worldcamVisibilityInput")] LayoutElement worldcamVisibilityObj = null;
		[UIComponent("smoothfollowTab")] Tab smoothfollowTab = null;
		[UIComponent("follow360Tab")] Tab follow360Tab = null;
		[UIComponent("viewRectTab")] internal Tab viewRectTab = null;
		[UIComponent("tabSelector")] TabSelector tabSelector = null;

		internal static Cam2 cam { get; private set; }

		static string[] props;

		void Awake() {
			// Dont really care which cam it is, this is just for BSML to init
			cam = CamManager.cams.Values.First();

			props ??= typeof(SettingsView).GetProperties(
				BindingFlags.Instance | BindingFlags.NonPublic
			).Select(x => x.Name).ToArray();

			scenes ??= Enum.GetValues(typeof(SceneTypes)).Cast<SceneTypes>().Select(x => new SceneToggle() { type = x, host = this }).ToArray();
		}
		#region variables
		internal string camName {
			get => cam.name;
			set {
				if(CamManager.RenameCamera(cam, value))
					Coordinator.instance.camList.list.TableView.ReloadData();
				NotifyPropertyChanged("camName");
			}
		}
		internal CameraType type {
			get => cam.settings.type;
			set {
				if(value == CameraType.FirstPerson) {
					cam.settings.targetPos = UnityEngine.Vector3.zero;
					NotifyPropertyChanged("zOffset");
				} else if(!cam.settings.canPosition) {
					cam.settings.targetPos = new UnityEngine.Vector3(0, 1.5f, 1f);
				}
				cam.settings.targetRot = UnityEngine.Vector3.zero;
				cam.settings.type = value;
				NotifyPropertyChanged("xRotation");
				ToggleSettingVisibility();
			}
		}
		internal WorldCamVisibility worldCamVisibility { get => cam.settings.worldCamVisibility; set { cam.settings.worldCamVisibility = value; } }
		internal float FOV { get => cam.settings.effectiveFOV; set { cam.settings.FOV = value; } }
		internal float renderScale { get => cam.settings.renderScale; set { cam.settings.renderScale = value; } }
		internal int antiAliasing { get => cam.settings.antiAliasing; set { cam.settings.antiAliasing = value; } }
		internal float previewSize { get => cam.settings.previewScreenSize; set { cam.settings.previewScreenSize = value; } }

		internal float zOffset {
			get => cam.settings.targetPos.z;
			set {
				cam.settings.targetPos.z = value;
				cam.settings.ApplyPositionAndRotation();
			}
		}

		internal WallVisiblity visibility_Walls {
			get => cam.settings.visibleObjects.Walls; set { cam.settings.visibleObjects.Walls = value; }
		}
		internal NoteVisibility visibility_Notes {
			get => cam.settings.visibleObjects.Notes; set { cam.settings.visibleObjects.Notes = value; }
		}
		internal bool visibility_Debris {
			get => cam.settings.visibleObjects.Debris; set { cam.settings.visibleObjects.Debris = value; }
		}
		internal bool visibility_UI {
			get => cam.settings.visibleObjects.UI; set { cam.settings.visibleObjects.UI = value; }
		}
		internal AvatarVisibility visibility_Avatar {
			get => cam.settings.visibleObjects.Avatar; set { cam.settings.visibleObjects.Avatar = value; }
		}
		internal bool visibility_Floor {
			get => cam.settings.visibleObjects.Floor; set { cam.settings.visibleObjects.Floor = value; }
		}
		internal bool visibility_CutParticles {
			get => cam.settings.visibleObjects.CutParticles; set { cam.settings.visibleObjects.CutParticles = value; }
		}
		internal bool visibility_Sabers {
			get => cam.settings.visibleObjects.Sabers; set { cam.settings.visibleObjects.Sabers = value; }
		}
		internal bool visibility_EverythingElse {
			get => cam.settings.visibleObjects.EverythingElse; set { cam.settings.visibleObjects.EverythingElse = value; }
		}

		internal bool multiplayer_followSpectatorPlattform {
			get => cam.settings.Multiplayer.followSpectatorPlattform; set { cam.settings.Multiplayer.followSpectatorPlattform = value; }
		}

		internal bool smoothFollow_forceUpright {
			get => cam.settings.Smoothfollow.limits.rot_z == "0:0"; 
			set { 
				if(value) {
					cam.settings.Smoothfollow.limits.rot_z = "0:0";
				} else {
					cam.settings.Smoothfollow.limits.rot_z_min = float.NegativeInfinity;
					cam.settings.Smoothfollow.limits.rot_z_max = float.PositiveInfinity;
				}
			}
		}
		internal bool smoothFollow_followReplayPosition {
			get => cam.settings.Smoothfollow.followReplayPosition; set { cam.settings.Smoothfollow.followReplayPosition = value; }
		}
		internal float smoothFollow_position {
			get => cam.settings.Smoothfollow.position; set { cam.settings.Smoothfollow.position = value; }
		}
		internal float smoothFollow_rotation {
			get => cam.settings.Smoothfollow.rotation; set { cam.settings.Smoothfollow.rotation = value; }
		}

		internal bool modmapExt_moveWithMap {
			get => cam.settings.ModmapExtensions.moveWithMap; set { cam.settings.ModmapExtensions.moveWithMap = value; }
		}
		internal bool modmapExt_autoOpaqueWalls {
			get => cam.settings.ModmapExtensions.autoOpaqueWalls; set { cam.settings.ModmapExtensions.autoOpaqueWalls = value; }
		}
		internal bool modmapExt_autoHideHUD {
			get => cam.settings.ModmapExtensions.autoHideHUD; set { cam.settings.ModmapExtensions.autoHideHUD = value; }
		}

		internal bool follow360_moveWithMap {
			get => cam.settings.Follow360.enabled; set { cam.settings.Follow360.enabled = value; }
		}
		internal float follow360_smoothing {
			get => cam.settings.Follow360.smoothing; set { cam.settings.Follow360.smoothing = value; }
		}

		internal string postprocessing_transparencyMode {
			get => (string)transparencyModes[(int)cam.settings.PostProcessing.transparencyMode.Value];
			set {
				cam.settings.PostProcessing.transparencyMode = (TransparencyMode)transparencyModes.IndexOf(value);
				cam.UpdateRenderTextureAndView();
				NotifyPropertyChanged(nameof(transparencyEnabled));
				NotifyPropertyChanged(nameof(useColorThreshold));
			}
		}
		internal DepthSource postprocessing_transparencyDepthSource {
			get => cam.settings.PostProcessing.transparencyDepthSource;
			set {
				cam.settings.PostProcessing.transparencyDepthSource = value;
				cam.UpdateRenderTextureAndView();
			}
		}
		internal float postprocessing_transparencyThreshold {
			get => cam.settings.PostProcessing.transparencyThreshold;
			set => cam.settings.PostProcessing.transparencyThreshold = value;
		}
		internal bool transparencyEnabled => cam.settings.PostProcessing.transparencyMode != TransparencyMode.Off;
		internal bool useColorThreshold => cam.settings.PostProcessing.transparencyMode == TransparencyMode.DepthAndColor;

		internal float viewRect_x {
			get => cam.settings.viewRect.x; set => cam.settings.SetViewRect(value, null, null, null);
		}
		internal float viewRect_y {
			get => cam.settings.viewRect.y; set => cam.settings.SetViewRect(null, value, null, null);
		}
		internal float viewRect_width {
			get => cam.settings.viewRect.width; set => cam.settings.SetViewRect(null, null, value, null);
		}
		internal float viewRect_height {
			get => cam.settings.viewRect.height; set => cam.settings.SetViewRect(null, null, null, value);
		}
		internal bool viewRect_isLocked {
			get => cam.settings.isScreenLocked; set => cam.settings.isScreenLocked = value;
		}

		internal float xRotation {
			get => cam.settings.targetRot.x;
			set {
				cam.settings.targetRot.x = value;
				cam.settings.ApplyPositionAndRotation();
			}
		}

		internal bool misc_pivotingOffset {
			get => cam.settings.Smoothfollow.pivotingOffset; set { cam.settings.Smoothfollow.pivotingOffset = value; }
		}
		internal bool misc_orthographic {
			get => cam.settings.orthographic; set { cam.settings.orthographic = value; }
		}
		internal bool misc_MovementScript_enableInMenu {
			get => cam.settings.MovementScript.enableInMenu; set { cam.settings.MovementScript.enableInMenu = value; }
		}
		#endregion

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

		[UIAction("SetRenderDistanceNear")] void SetRenderDistanceNear() => cam.settings.farZ = 6f;
		[UIAction("SetRenderDistanceShort")] void SetRenderDistanceShort() => cam.settings.farZ = 10f;
		[UIAction("SetRenderDistanceUnlimited")] void SetRenderDistanceUnlimited() => cam.settings.farZ = 5000f;


		private static readonly List<object> types = new List<object> { CameraType.FirstPerson, CameraType.Positionable, CameraType.Follower };
		private static readonly List<object> transparencyModes = new List<object> { "Off", "Depth + Color", "Depth" };
		private static readonly List<object> depthSources = new List<object> { DepthSource.Rendered, DepthSource.Scene };
		private static readonly List<object> antiAliasingLevels = new List<object> { 1, 2, 4, 8 };
		private static readonly List<object> worldCamVisibilities = Enum.GetValues(typeof(WorldCamVisibility)).Cast<object>().ToList();
		private static readonly List<object> visibilities_Walls = Enum.GetValues(typeof(WallVisiblity)).Cast<object>().ToList();
		private static readonly List<object> visibilities_Notes = Enum.GetValues(typeof(NoteVisibility)).Cast<object>().ToList();
		private static readonly List<object> visibilities_Avatar = Enum.GetValues(typeof(AvatarVisibility)).Cast<object>().ToList();
		private SceneToggle[] scenes;

		class SceneToggle : NotifiableSettingsObj {
			internal SettingsView host;
			internal SceneTypes type;

			internal bool val {
				get => ScenesManager.settings.scenes[type].Contains(host.camName);
				set {
					var x = ScenesManager.settings.scenes[type];

					if(!value) {
						x.RemoveAll(c => c == host.camName);
					} else if(!x.Contains(host.camName)) {
						x.Add(host.camName);
					}
				}
			}
		}


		internal bool SetCam(Cam2 newCam) {
			if(cam == newCam)
				return false;

			SaveSettings();
			cam = newCam;

			ScenesManager.LoadGameScene(forceReload: true);

			CamManager.customScreen.Invalidate();
			CamManager.UpdateWorldCameraVisibility();

			if(cam == null)
				return true;

			ToggleSettingVisibility();

			foreach(var prop in props)
				NotifyPropertyChanged(prop);

			foreach(var x in scenes)
				x.NotifyPropertyChanged("val");

			return true;
		}

		internal void SaveSettings() {
			if(cam != null)
				cam.settings.Save();
			ScenesManager.settings.Save();
		}

		[UIAction("#post-parse")]
		private void Parsed() {
			cam = null;

			// Since BSML doesnt make all the inputs have the same width I need to to it myself for my own sanity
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

		private void ToggleSettingVisibility() {
			if(zOffsetSlider == null) return;

			zOffsetSlider.gameObject.SetActive(type == CameraType.FirstPerson);
			bool smooth = type == CameraType.FirstPerson || type == CameraType.Follower;
			xRotationSlider.gameObject.SetActive(smooth);
			pivotingOffsetToggle.gameObject.SetActive(type == CameraType.FirstPerson);
			followReplayToggle.gameObject.SetActive(type != CameraType.Follower);
			spectatorToggle.gameObject.SetActive(type != CameraType.Follower);
			movementScriptToggle.gameObject.SetActive(cam.settings.supportsMovementScript);
			copyFromLivButton.gameObject.SetActive(type == CameraType.Positionable);
			previewSizeSlider.gameObject.SetActive(cam.settings.canPosition);
			modmapExt_moveWithMapSlider.gameObject.SetActive(type == CameraType.Positionable);
			worldcamVisibilityObj.gameObject.SetActive(cam.settings.canPosition);
			smoothfollowTab.IsVisible = smooth;
			follow360Tab.IsVisible = type == CameraType.Positionable;

			// Apparently this is the best possible way to programmatically switch the selected tab
			tabSelector.TextSegmentedControl.SelectCellWithNumber(0);
			AccessTools.Method(typeof(TabSelector), "TabSelected").Invoke(tabSelector, new object[] { tabSelector.TextSegmentedControl, 0 });
		}
	}

	class CamList : BSMLResourceViewController {
		public override string ResourceName => "Camera2.UI.Views.camList.bsml";

		private readonly string cam2Version = $"Version {Assembly.GetExecutingAssembly().GetName().Version.ToString(3)} by Kinsi55";

		[UIComponent("deleteButton")] public NoTransitionsButton deleteButton = null;
		[UIComponent("camList")] public CustomCellListTableData list = null;
		public List<CamListCellWrapper> listData = new List<CamListCellWrapper>();
		public IEnumerable<CamListCellWrapper> listDataOrdered => listData.OrderByDescending(x => x.cam.settings.layer);
		List<object> cams => listDataOrdered.ToList<object>();

		public class CamListCellWrapper {
			public Cam2 cam { get; private set; }

			public CamListCellWrapper(Cam2 cam) => this.cam = cam;

			public string name => cam.name;

			int sceneCount => ScenesManager.settings.scenes.Values.Count(x => x.Contains(name)) + ScenesManager.settings.customScenes.Values.Count(x => x.Contains(name));

			string details => $"{cam.settings.type}, assigned to {sceneCount} {(sceneCount == 1 ? "Scene" : "Scenes")}";
			string layerUIText => $"Layer {cam.settings.layer}{(CamManager.cams.Values.Count(x => x.settings.layer == cam.settings.layer) > 1 ? " <color=#d5a145>⚠</color>" : "")}";

			[UIComponent("bgContainer")] ImageView bg = null;

			[UIAction("refresh-visuals")]
			public void Refresh(bool selected, bool highlighted) {
				var x = new UnityEngine.Color(0, 0, 0, 0.45f);

				if(selected || highlighted)
					x.a = selected ? 0.9f : 0.6f;

				bg.color = x;
			}
		}

		internal void UpdateCamListUI() {
			//var x = Sprite.Create(cam.screenImage.material, new Rect(0, 0, cam.renderTexture.width, cam.renderTexture.width), new Vector2(0.5f, 0.5f));
			list.Data = cams;
			list.TableView.ReloadData();
			deleteButton.interactable = listData.Count > 1;
		}

		[UIAction("#post-parse")]
		internal void Init() {
			listData.Clear();

			listData.AddRange(CamManager.cams.Values.Select(x => new CamListCellWrapper(x)));
			UpdateCamListUI();
		}

		[UIAction("SelectCamera")]
		void SelectCamera(TableView tableView, CamListCellWrapper row) => Coordinator.instance.ShowSettingsForCam(row.cam);

		Cam2 GetNewCam(string name) {
			var cam = CamManager.AddNewCamera(name);
			cam.settings.SetViewRect(
				UnityEngine.Random.Range(0, 0.2f),
				UnityEngine.Random.Range(0, 0.2f),
				1f / 3,
				1f / 3
			);

			return cam;
		}

		void AddCam(Cam2 cam) {
			cam.settings.ApplyPositionAndRotation();

			listData.Insert(0, new CamListCellWrapper(cam));
			UpdateCamListUI();
			Coordinator.instance.ShowSettingsForCam(cam);
		}

		void AddCamDefault() => AddCam(GetNewCam("Unnamed Camera"));

		void AddCamSideview() {
			var cam = CamManager.AddNewCamera("Side View");

			cam.settings.type = CameraType.Positionable;
			cam.settings.FOV = 75;
			cam.settings.SetViewRect(0, 0, .195f, .395f);
			cam.settings.targetPos = new UnityEngine.Vector3(3, 1.2f, 0);
			cam.settings.targetRot = new UnityEngine.Vector3(0, -90f, 0);
			cam.settings.visibleObjects.Walls = WallVisiblity.Hidden;
			cam.settings.visibleObjects.Debris = false;
			cam.settings.visibleObjects.UI = false;
			cam.settings.visibleObjects.Floor = false;
			cam.settings.visibleObjects.CutParticles = false;
			cam.settings.farZ = 10f;

			AddCam(cam);
		}

		void AddCamBackview() {
			var cam = CamManager.AddNewCamera("Back View");

			cam.settings.type = CameraType.Positionable;
			cam.settings.FOV = 42;
			cam.settings.SetViewRect(0.8f, 0, .2f, .3f);
			cam.settings.targetPos = new UnityEngine.Vector3(0, 1.5f, -1.3f);
			cam.settings.visibleObjects.Walls = WallVisiblity.Hidden;
			cam.settings.visibleObjects.Debris = false;
			cam.settings.visibleObjects.UI = false;
			cam.settings.visibleObjects.Floor = false;
			cam.settings.visibleObjects.CutParticles = false;
			cam.settings.farZ = 6f;
			cam.settings.orthographic = true;

			AddCam(cam);
		}

		void AddCamThirdperson() {
			var cam = GetNewCam("Static Thirdperson");

			cam.settings.type = CameraType.Positionable;
			cam.settings.FOV = 75;
			cam.settings.targetPos = new UnityEngine.Vector3(1.93f, 2.32f, -2.45f);
			cam.settings.targetRot = new UnityEngine.Vector3(16.48f, 335.78f, 0.81f);

			AddCam(cam);
		}

		void AddCamAvatarFaceCam() {
			var cam = GetNewCam("Facecam");

			cam.settings.type = CameraType.FirstPerson;
			cam.settings.FOV = 75;
			cam.settings.targetPos = new UnityEngine.Vector3(0, -0.1f, 0.5f);
			cam.settings.targetRot = new UnityEngine.Vector3(0, 180f, 0);

			cam.settings.Smoothfollow.followReplayPosition = false;
			cam.settings.Smoothfollow.limits.rot_z = "0:0";
			cam.settings.Smoothfollow.position = 8f;
			cam.settings.Smoothfollow.rotation = 3f;

			cam.settings.visibleObjects.Avatar = AvatarVisibility.ForceVisibleInFP;
			cam.settings.visibleObjects.UI = false;

			AddCam(cam);
		}


		void DeleteCam() {
			listData.Remove(listData.Find(x => x.cam == SettingsView.cam));
			CamManager.DeleteCamera(SettingsView.cam);
			UpdateCamListUI();
			Coordinator.instance.ShowSettingsForCam(listDataOrdered.First().cam);
		}

		void ChangeLayer(int diff) {
			SettingsView.cam.settings.layer += diff;
			Coordinator.instance.camList.UpdateCamListUI();
			Coordinator.instance.ShowSettingsForCam(SettingsView.cam, true);
		}

		void LayerIncrease() => ChangeLayer(1);
		void LayerDecrease() => ChangeLayer(-1);

		void UnlockCamPosTab() => Coordinator.instance.settingsView.viewRectTab.IsVisible = true;

		void ShowGithub() => Process.Start("https://github.com/kinsi55/CS_BeatSaber_Camera2");
		void ShowWiki() => Process.Start("https://github.com/kinsi55/CS_BeatSaber_Camera2/wiki");

		[UIComponent("sponsorsText")] CurvedTextMeshPro sponsorsText = null;
		void OpenSponsorsLink() => Process.Start("https://github.com/sponsors/kinsi55");
		void OpenSponsorsModal() {
			sponsorsText.text = "Loading...";
			Task.Run(() => {
				string desc = "Failed to load";
				try {
					desc = (new WebClient()).DownloadString("http://kinsi.me/sponsors/bsout.php");
				} catch { }

				_ = IPA.Utilities.Async.UnityMainThreadTaskScheduler.Factory.StartNew(() => {
					sponsorsText.text = desc;
					// There is almost certainly a better way to update / correctly set the scrollbar size...
					sponsorsText.gameObject.SetActive(false);
					sponsorsText.gameObject.SetActive(true);
				});
			}).ConfigureAwait(false);
		}
	}

	class Coordinator : FlowCoordinator {
		internal static Coordinator instance { get; private set; }

		internal SettingsView settingsView;
		internal CamList camList;
		internal PreviewView previewView;

		public void Awake() {
			instance = this;

			if(camList == null)
				camList = BeatSaberUI.CreateViewController<CamList>();

			if(settingsView == null)
				settingsView = BeatSaberUI.CreateViewController<SettingsView>();

			if(previewView == null)
				previewView = BeatSaberUI.CreateViewController<PreviewView>();
		}

		public void ShowSettingsForCam(Cam2 cam, bool reselect = false) {
			SetTitle($"Camera2 | {cam.name}");

			if(!settingsView.SetCam(cam) && !reselect)
				return;

			var cellIndex = Array.FindIndex(camList.listDataOrdered.ToArray(), x => x.cam == cam);

			camList.list.TableView.SelectCellWithIdx(cellIndex);
			camList.list.TableView.ScrollToCellWithIdx(cellIndex, TableView.ScrollPositionType.Center, false);
		}

		protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling) {
			try {
				if(!firstActivation) {
					if(camList != null)
						camList.Init();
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

	class NotifiableSettingsObj : INotifyPropertyChanged {
		public event PropertyChangedEventHandler PropertyChanged;
		internal void NotifyPropertyChanged([CallerMemberName] string propertyName = "") {
			try {
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
			} catch(Exception ex) {
				Plugin.Log?.Error($"Error Invoking PropertyChanged: {ex.Message}");
				Plugin.Log?.Error(ex);
			}
		}

		internal void NotifyPropertiesChanged() {
			foreach(var x in GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
				NotifyPropertyChanged(x.Name);
		}
	}
}
