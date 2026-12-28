using Camera2.Behaviours;
using Camera2.Configuration;
using Camera2.Managers;

namespace Camera2.UI {
	partial class CamList {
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

			UpdateCamListUI();
			Coordinator.instance.ShowSettingsForCam(cam);
		}

		void AddCamDefault() => AddCam(GetNewCam("Unnamed Camera"));

		static void HideEnvironment(Cam2 cam) {
			cam.settings.visibleObjects.Walls = WallVisiblity.Hidden;
			cam.settings.visibleObjects.Debris = false;
			cam.settings.visibleObjects.UI = false;
			cam.settings.visibleObjects.Floor = false;
			cam.settings.visibleObjects.CutParticles = false;
			cam.settings.visibleObjects.EverythingElse = false;
		}

		void AddCamSideview() {
			var cam = CamManager.AddNewCamera("Side View");

			cam.settings.type = CameraType.Positionable;
			cam.settings.FOV = 75;
			cam.settings.SetViewRect(0, 0, .195f, .395f);
			cam.settings.targetPos = new UnityEngine.Vector3(3, 1.2f, 0);
			cam.settings.targetRot = new UnityEngine.Vector3(0, -90f, 0);
			HideEnvironment(cam);
			cam.settings.farZ = 10f;

			AddCam(cam);
		}

		void AddCamBackview() {
			var cam = CamManager.AddNewCamera("Back View");

			cam.settings.type = CameraType.Positionable;
			cam.settings.FOV = 42;
			cam.settings.SetViewRect(0.8f, 0, .2f, .3f);
			cam.settings.targetPos = new UnityEngine.Vector3(0, 1.5f, -1.3f);
			HideEnvironment(cam);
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

			cam.settings.type = CameraType.Follower;
			cam.settings.FOV = 67;
			cam.settings.targetPos = new UnityEngine.Vector3(0.3f, 0.2f, 1.5f);

			cam.settings.Smoothfollow.followReplayPosition = false;
			cam.settings.Smoothfollow.position = 8f;
			cam.settings.Smoothfollow.rotation = 3f;

			cam.settings.visibleObjects.Avatar = AvatarVisibility.ForceVisibleInFP;
			cam.settings.visibleObjects.UI = false;

			AddCam(cam);
		}
	}
}
