using Camera2.Behaviours;
using Camera2.HarmonyPatches;
using Camera2.Utils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;

namespace Camera2.Managers {

#if DEBUG
	public
#endif
	static class CamManager {
		public static Dictionary<string, Cam2> cams { get; private set; } = new Dictionary<string, Cam2>();
		internal static CamerasViewport customScreen { get; private set; }
		public static int clearedBaseCullingMask { get; private set; }

		public static void Init() {
			clearedBaseCullingMask = HookMainCamera.current.camera.cullingMask;

			foreach(int mask in Enum.GetValues(typeof(VisibilityMasks)))
				clearedBaseCullingMask &= ~mask;

			customScreen = new GameObject("Cam2_Viewport").AddComponent<CamerasViewport>();

			LoadCameras();

			ScenesManager.settings.Load();

			XRSettings.gameViewRenderMode = GameViewRenderMode.None;

			new GameObject("Cam2_Positioner", typeof(CamPositioner));
		}

		private static void LoadCameras(bool reload = false) {
			if(!Directory.Exists(ConfigUtil.CamsDir))
				Directory.CreateDirectory(ConfigUtil.CamsDir);

			var loadedNames = new List<string>();

			foreach(var cam in Directory.GetFiles(ConfigUtil.CamsDir, "*.json")) {
				try {
					var name = Path.GetFileNameWithoutExtension(cam);

					InitCamera(name, true, reload);

					if(reload)
						loadedNames.Add(name);
				} catch(Exception ex) {
					Plugin.Log.Error($"Failed to load Camera {Path.GetFileName(cam)}");
					Plugin.Log.Error(ex);
				}
			}
			if(reload) foreach(var deletedCam in cams.Where(x => !loadedNames.Contains(x.Key)).ToArray()) {
				GameObject.Destroy(deletedCam.Value.gameObject);
				cams.Remove(deletedCam.Key);
			}

			if(cams.Count == 0)
				InitCamera("Main", false);
		}

		public static void Reload() {
			LoadCameras(true);
			ScenesManager.settings.Load();
		}

		public static void ApplyCameraValues(bool bitMask = false, bool worldCam = false, bool posRot = false) {
			foreach(var cam in cams.Values) {
				if(bitMask) cam.settings.ApplyLayerBitmask();
				if(worldCam) cam.ShowWorldCamIfNecessary();
				if(posRot) cam.settings.ApplyPositionAndRotation();
			}
		}

		public static Cam2 InitCamera(string name, bool loadConfig = true, bool reload = false) {
			if(cams.TryGetValue(name, out var cam)) {
				if(reload) {
					cam.settings.Reload();
					return cam;
				}

				throw new Exception("Already exists??");
			}

			// Keep the clone inactive until unwanted behaviours have been removed.
			var root = new GameObject($"Cam2_{name}");
			root.SetActive(false);
			cam = root.AddComponent<Cam2>();

			try {
				cam.Init(name, loadConfig);
				root.SetActive(true);
			} catch {
				GameObject.DestroyImmediate(root);
				throw;
			}

			cams[name] = cam;

			return cam;
		}

		public static Cam2 AddNewCamera(string namePrefix = "Unnamed Camera") {
			var nameToUse = namePrefix;
			var i = 2;

			while(cams.ContainsKey(nameToUse))
				nameToUse = $"{namePrefix}{i++}";

			return InitCamera(nameToUse, false);
		}

		public static void DeleteCamera(Cam2 cam) {
			var name = cam.name;
			if(!cams.TryGetValue(name, out var current) || current != cam)
				return;

			cams.Remove(name);

			var cfgPath = ConfigUtil.GetCameraPath(name);

			GameObject.DestroyImmediate(cam.gameObject);

			if(File.Exists(cfgPath))
				File.Delete(cfgPath);

			foreach(var x in ScenesManager.settings.scenes.Values)
				x.RemoveAll(camera => camera == name);

			foreach(var x in ScenesManager.settings.customScenes.Values)
				x.RemoveAll(camera => camera == name);

			ScenesManager.settings.Save();
		}

		public static bool RenameCamera(Cam2 cam, string newName) {
			if(cams.ContainsKey(newName))
				return false;

			if(!cams.ContainsValue(cam))
				return false;

			newName = string.Concat(newName.Split(Path.GetInvalidFileNameChars())).Trim();

			if(newName.Length == 0)
				return false;

			var oldName = cam.name;

			if(newName == oldName)
				return true;

			cams[newName] = cam;
			cams.Remove(oldName);

			foreach(var scene in ScenesManager.settings.scenes.Values) {
				if(!scene.Contains(oldName))
					continue;

				scene.Add(newName);
				scene.Remove(oldName);
			}

			cam.settings.Save();
			File.Move(cam.configPath, ConfigUtil.GetCameraPath(newName));
			cam.name = newName;
			ScenesManager.settings.Save();

			return true;
		}
	}
}
