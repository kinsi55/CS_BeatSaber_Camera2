using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using BeatSaberMarkupLanguage.Components;
using Camera2.Behaviours;
using Camera2.Managers;
using HMUI;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;

namespace Camera2.UI {
	partial class CamList : BSMLResourceViewController {
		public override string ResourceName => "Camera2.UI.Views.camList.bsml";

		private readonly string cam2Version = $"Version {Assembly.GetExecutingAssembly().GetName().Version.ToString(3)} by Kinsi55";

		[UIComponent("deleteButton")] public NoTransitionsButton deleteButton = null;
		[UIComponent("camList")] public CustomCellListTableData list = null;
		List<CamListCellWrapper> rows => (List<CamListCellWrapper>)list.Data;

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
				bg.color = new UnityEngine.Color(0, 0, 0, selected ? 0.9f : highlighted ? 0.6f : 0.45f);
			}
		}

		internal void Select(Cam2 cam) {
			int index = rows.FindIndex(row => row.cam == cam);
			list.TableView.SelectCellWithIdx(index);
			list.TableView.ScrollToCellWithIdx(index, TableView.ScrollPositionType.Center, false);
		}

		[UIAction("#post-parse")]
		internal void UpdateCamListUI() {
			list.Data = CamManager.cams.Values
				.OrderByDescending(cam => cam.settings.layer)
				.Select(cam => new CamListCellWrapper(cam))
				.ToList();
			list.TableView.ReloadData();
			deleteButton.interactable = rows.Count > 1;
		}

		[UIAction("SelectCamera")]
		void SelectCamera(TableView tableView, CamListCellWrapper row) => Coordinator.instance.ShowSettingsForCam(row.cam);

		void DeleteCam() {
			CamManager.DeleteCamera(SettingsView.cam);
			UpdateCamListUI();
			Coordinator.instance.ShowSettingsForCam(rows[0].cam);
		}

		void ChangeLayer(int diff) {
			SettingsView.cam.settings.layer += diff;
			UpdateCamListUI();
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
}
