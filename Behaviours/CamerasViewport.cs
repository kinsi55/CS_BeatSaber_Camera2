using Camera2.HarmonyPatches;
using Camera2.Managers;
using Camera2.Utils;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Camera2.Behaviours {
	class CamerasViewport : MonoBehaviour {
		readonly List<Cam2> views = new List<Cam2>();
		readonly List<RawImage> images = new List<RawImage>();
		Vector2 screenSize;
		bool dirty;
		Cam2 dragging;
		Vector2 start, corner, lastMouse;
		Rect preview;
		RawImage background;

		void Awake() {
			DontDestroyOnLoad(gameObject);
			var canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = short.MinValue;
			background = CreateImage("Background");
			background.texture = Plugin.Checkerboard;
			background.rectTransform.anchorMin = Vector2.zero;
			background.rectTransform.anchorMax = Vector2.one;
#if DEBUG
			background.enabled = false;
#endif
		}

		RawImage CreateImage(string name) {
			var image = new GameObject(name, typeof(RectTransform)).AddComponent<RawImage>();
			image.rectTransform.SetParent(transform, false);
			image.rectTransform.sizeDelta = Vector2.zero;
			image.raycastTarget = false;
			return image;
		}

		void OnEnable() => Invalidate();

		void OnDisable() => dragging = null;

		public void Invalidate() => dirty = true;

		void LateUpdate() {
			if(!dirty)
				return;

			dirty = false;
			views.Clear();
			foreach(var cam in CamManager.cams.Values) {
				if(!cam.isActiveAndEnabled)
					continue;

				// Keep equal layers in camera order, with the selected view on top.
				int index = views.Count;
				while(index > 0 && Layer(views[index - 1]) > Layer(cam))
					index--;
				views.Insert(index, cam);
			}

			while(images.Count < views.Count)
				images.Add(CreateImage("Camera view"));

			for(int i = 0; i < images.Count; i++) {
				var image = images[i];
				image.gameObject.name = i < views.Count ? views[i].name : "Camera view";
				image.gameObject.SetActive(i < views.Count);
				if(i >= views.Count) {
					image.texture = null;
					continue;
				}

				var cam = views[i];
				var rect = ViewRect(cam);
				image.texture = cam.renderTexture;
				image.material = cam.settings.renderScale == 1f ? null : Plugin.CatmullRomMaterial;
				image.rectTransform.anchorMin = rect.min;
				image.rectTransform.anchorMax = rect.max;

				// Keep render order identical to the canvas, including layer ties and selection.
				cam.UCamera.depth = i + 1;
				if(cam.settings.PostProcessing.transparencyMode == TransparencyMode.Composite)
					DrawBackground(i, rect);
				else
					cam.RemoveComposite();
			}
		}

		Rect ViewRect(Cam2 cam) => cam == dragging ? preview : cam.settings.viewRect.ToRect();

		void DrawBackground(int index, Rect rect) {
			var cam = views[index];
			var composite = cam.composite ??= new CompositeBackground(cam.UCamera);
			composite.Begin(rect);

			// A fully covering opaque view already includes everything we need below it.
			int first = index - 1;
			for(; first >= 0; first--) {
				var lower = views[first];
				var area = ViewRect(lower);
				if(!lower.settings.PostProcessing.usesDepth &&
					area.xMin <= rect.xMin && area.yMin <= rect.yMin && area.xMax >= rect.xMax && area.yMax >= rect.yMax)
					break;
			}
			if(first < 0 && background.enabled)
				composite.Draw(background, new Rect(0, 0, 1, 1));
			for(int i = Mathf.Max(0, first); i < index; i++)
				composite.Draw(images[i], ViewRect(views[i]));
		}

		static int Layer(Cam2 cam) => cam.isCurrentlySelectedInSettings ? int.MaxValue : cam.settings.layer;

		void Update() {
			if(Input.anyKeyDown)
				HandleShortcuts();

			var size = new Vector2(Screen.width, Screen.height);
			if(size != screenSize) {
				screenSize = size;
				background.uvRect = new Rect(Vector2.zero, size / 32f);
				foreach(var cam in CamManager.cams.Values)
					cam.UpdateRenderTextureAndView();
				Invalidate();
			}

			bool flying = HookFPFCToggle.isInFPFC;
			if(flying && dragging == null)
				return;

			Vector2 mouse = Input.mousePosition;
			var point = mouse / screenSize;
			if(dragging != null) {
				var rect = dragging.settings.viewRect.ToRect();
				var next = DragRect(rect, corner, point - start);
				if(next != preview) {
					preview = next;
					Invalidate();
				}

				if(flying || !Input.GetMouseButton(0) || !dragging.isActiveAndEnabled) {
					if(preview != rect) {
						dragging.settings.SetViewRect(preview.x, preview.y, preview.width, preview.height);
						dragging.settings.Save();
					}
					dragging = null;
					Invalidate();
				}
				return;
			}

			bool clicked = Input.GetMouseButtonDown(0);
			if(!Application.isFocused || (!clicked && mouse == lastMouse))
				return;

			lastMouse = mouse;
			if(!new Rect(0, 0, 1, 1).Contains(point))
				return;

			for(int i = views.Count - 1; i >= 0; i--) {
				var cam = views[i];
				if(!cam || !cam.isActiveAndEnabled || (cam.settings.isScreenLocked && UI.CameraUI.selectedCamera != cam))
					continue;

				var rect = cam.settings.viewRect.ToRect();
				if(!rect.Contains(point))
					continue;

				var edge = CornerAt(rect, point, screenSize);
				if(edge != Vector2.zero)
					WinAPI.SetCursor(edge.x == edge.y ? WinAPI.WindowsCursor.IDC_SIZENESW : WinAPI.WindowsCursor.IDC_SIZENWSE);

				if(clicked) {
					dragging = cam;
					start = point;
					corner = edge;
					preview = rect;
				}
				break;
			}
		}

		static Vector2 CornerAt(Rect rect, Vector2 point, Vector2 size) {
			var min = (point - rect.min) * size;
			var max = (rect.max - point) * size;
			if(Mathf.Min(min.x, max.x) > 25 || Mathf.Min(min.y, max.y) > 25)
				return Vector2.zero;

			return new Vector2(min.x < max.x ? -1 : 1, min.y < max.y ? -1 : 1);
		}

		static Rect DragRect(Rect rect, Vector2 corner, Vector2 delta) {
			if(delta == Vector2.zero)
				return rect;

			const float minSize = 0.05f;
			if(corner == Vector2.zero) {
				rect.x = Mathf.Clamp(rect.x + delta.x, 0, 1 - rect.width);
				rect.y = Mathf.Clamp(rect.y + delta.y, 0, 1 - rect.height);
			} else {
				if(corner.x < 0) rect.xMin = Mathf.Clamp(rect.xMin + delta.x, 0, rect.xMax - minSize);
				else rect.xMax = Mathf.Clamp(rect.xMax + delta.x, rect.xMin + minSize, 1);
				if(corner.y < 0) rect.yMin = Mathf.Clamp(rect.yMin + delta.y, 0, rect.yMax - minSize);
				else rect.yMax = Mathf.Clamp(rect.yMax + delta.y, rect.yMin + minSize, 1);
			}
			return rect;
		}

		static void HandleShortcuts() {
#if DEBUG
			if(Input.GetKeyDown(KeyCode.F8)) {
				CamPostProcessor.CycleDepthView();
				return;
			}
#endif
			if(Input.GetKeyDown(KeyCode.F1)) {
				if(Input.GetKey(KeyCode.LeftControl) && Input.GetKey(KeyCode.LeftShift)) {
					Plugin.Log.Info("Reloading Camera2 Config...");
					MovementScriptManager.LoadMovementScripts();
					CamManager.Reload();
				} else {
					ScenesManager.LoadGameScene();
				}
				return;
			}
#if DEV
			if(Input.GetKeyDown(KeyCode.F7)) {
				Plugin.LoadShaders();
				CamManager.customScreen.Invalidate();
				return;
			}
#endif
			foreach(var binding in ScenesManager.settings.customSceneBindings) {
				if(Input.GetKeyDown(binding.Key)) {
					ScenesManager.SwitchToCustomScene(binding.Value);
					break;
				}
			}
		}
	}
}
