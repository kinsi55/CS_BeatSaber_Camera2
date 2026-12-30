using Camera2.HarmonyPatches;
using System.Linq;
using UnityEngine;
using VRUIControls;

namespace Camera2.Behaviours {
	class CamPositioner : MonoBehaviour {
		//private static VRPointer pointer;
		private static VRController controller;
		private static Cam2 grabbedCamera = null;
		private static Transform camTransform;

		private static Vector3 grabStartPos;
		private static Quaternion grabStartRot;

		public void Awake() {
			DontDestroyOnLoad(gameObject);
		}

		public static void BeingDragCamera(Cam2 camera) {
			if(grabbedCamera != null)
				FinishCameraMove();

			var controllers = Resources.FindObjectsOfTypeAll<VRLaserPointer>();

			controller = (!HookFPFCToggle.isInFPFC ? 
				controllers.LastOrDefault(x => x.isActiveAndEnabled) : 
				controllers.LastOrDefault(x =>
				{
					var controllerTransform = x.transform;
					return controllerTransform.eulerAngles + controllerTransform.position != Vector3.zero;
				})
			)?.GetComponentInParent<VRController>();

			if(controller == null)
				return;

			grabbedCamera = camera;
			camTransform = camera.UCamera.transform;

			grabStartPos = controller.transform.InverseTransformPoint(camTransform.position);
			grabStartRot = Quaternion.Inverse(controller.rotation) * camTransform.rotation;

			grabbedCamera.worldCam.SetPreviewPositionAndSize(false);
		}

		public void Update() {
			if(grabbedCamera != null) {
				if(controller != null && grabbedCamera.worldCam.isActiveAndEnabled) {
					var position = controller.transform.TransformPoint(grabStartPos);
					if(grabbedCamera.settings.type == Configuration.CameraType.Follower) {
						var space = grabbedCamera.transformchain.playerSpace;
						grabbedCamera.settings.targetPos = space == null ? position : space.InverseTransformPoint(position);
					} else {
						var chain = grabbedCamera.transformchain;
						chain.offset = chain.ToOffset(new Pose(position, controller.rotation * grabStartRot));
						var r = chain.offset.rotation.eulerAngles;
						chain.offset.rotation = Quaternion.Euler(Snap(r.x), Snap(r.y), Snap(r.z));
					}

					if(controller.triggerValue > 0.5f || (HookFPFCToggle.isInFPFC && Input.GetMouseButton(0)))
						return;
				}

				FinishCameraMove();
			}
		}

		static float Snap(float angle) {
			float nearest = Mathf.Round(angle / 45f) * 45f;
			return Mathf.Abs(nearest - angle) <= 4f ? nearest : angle;
		}

		private static void FinishCameraMove() {
			if(grabbedCamera == null) return;

			if(grabbedCamera.settings.type == Configuration.CameraType.Positionable) {
				grabbedCamera.settings.targetPos = grabbedCamera.transformchain.offset.position;
				grabbedCamera.settings.targetRot = grabbedCamera.transformchain.offset.rotation.eulerAngles;
				grabbedCamera.settings.ApplyPositionAndRotation();
			}

			grabbedCamera.worldCam.SetPreviewPositionAndSize(true);

			grabbedCamera.settings.Save();

			grabbedCamera = null;
		}
	}
}
