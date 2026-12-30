using Camera2.Managers;
using Camera2.Utils;
using HarmonyLib;
using IPA;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPALogger = IPA.Logging.Logger;

namespace Camera2 {
	[Plugin(RuntimeOptions.SingleStartInit)]
	public class Plugin {
		internal static Plugin Instance { get; private set; }
		internal static IPALogger Log { get; private set; }

		internal static Harmony harmony { get; private set; }

		internal static Material ShaderMat_LuminanceKey;
		internal static Material CompositeMaterial;
		internal static Material CatmullRomMaterial;
#if DEBUG
		internal static Material DepthComparison;
#endif
		internal static Material ShaderMat_Outline;
		internal static Shader Shader_VolumetricBlit;
		internal static Texture2D Checkerboard;
		internal static Mesh CameraMesh;
		internal static Material CameraMaterial, CameraHoverMaterial;
		internal static Mesh CalibrationMarkerMesh;
		internal static Material CalibrationMarkerMaterial;

		[Init]
		/// <summary>
		/// Called when the plugin is first loaded by IPA (either when the game starts or when the plugin is enabled if it starts disabled).
		/// [Init] methods that use a Constructor or called before regular methods like InitWithConfig.
		/// Only use [Init] with one Constructor.
		/// </summary>
		public void Init(IPALogger logger) {
			Instance = this;
			Log = logger;

			Log.Info("Camera2 loaded");
			LoadShaders();
		}

		internal static void LoadShaders() {
#if !DEV
			using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Camera2.Shaders.camera2utils");
			var bundle = AssetBundle.LoadFromStream(stream);
#else
			var bundle = AssetBundle.LoadFromFile(DevBundlePath());
#endif
			Checkerboard = bundle.LoadAsset<Texture2D>("checkerboard.asset");
			CameraMesh = bundle.LoadAsset<Mesh>("camera.asset");
			CameraMaterial = new Material(bundle.LoadAsset<Shader>("camerahandle.shader"));
			CameraHoverMaterial = new Material(CameraMaterial) { color = Color.cyan };
			CalibrationMarkerMesh = bundle.LoadAsset<Mesh>("calibrationmarker.asset");
			CalibrationMarkerMaterial = new Material(CameraMaterial) { renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay };
			CalibrationMarkerMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
			CalibrationMarkerMaterial.SetInt("_ZWrite", 0);
			ShaderMat_LuminanceKey = new Material(bundle.LoadAsset<Shader>("luminancekey.shader"));
			CompositeMaterial = new Material(bundle.LoadAsset<Shader>("composite.shader"));
			CatmullRomMaterial = new Material(bundle.LoadAsset<Shader>("catmullrom.shader"));
			ShaderMat_Outline = new Material(bundle.LoadAsset<Shader>("texouline.shader"));
			Shader_VolumetricBlit = bundle.LoadAsset<Shader>("volumetricblit.shader");
#if DEBUG
			DepthComparison = new Material(bundle.LoadAsset<Shader>("depthcomparison.shader"));
#endif
			bundle.Unload(false);
		}

#if DEV
		static string DevBundlePath([System.Runtime.CompilerServices.CallerFilePath] string file = "") =>
			System.IO.Path.Combine(System.IO.Path.GetDirectoryName(file), "Shaders", "camera2utils");
#endif

		[OnStart]
		public void OnApplicationStart() {
			harmony = new Harmony("Kinsi55.BeatSaber.Cam2");
			harmony.PatchAll(Assembly.GetExecutingAssembly());

			MovementScriptManager.LoadMovementScripts();

			SceneManager.activeSceneChanged += SceneUtil.OnActiveSceneChanged;

			// Marinate the Reflection stuff off-thread so the loading of cameras later is less blocking
			Task.Run(() => {
				CustomNotesUtil.Reflect();
				if(ScoresaberUtil.Reflect())
					SDK.ReplaySources.Register(new ScoresaberUtil.SSReplaySource());
			});

			UI.CameraUI.Init();
		}

		[OnExit]
		public void OnApplicationQuit() {
			harmony.UnpatchSelf();
		}
	}

#if DEBUG
	public static class lol {
		public static string GetPath(this Transform current) {
			if(current.parent == null)
				return "/" + current.name;
			return current.parent.GetPath() + "/" + current.name;
		}
	}
#endif
}
