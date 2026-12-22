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
					var pose = grabbedCamera.transformchain.ToOffset(new Pose(
						controller.transform.TransformPoint(grabStartPos), controller.rotation * grabStartRot));
					grabbedCamera.transformchain.offset.position = pose.position;
					var r = pose.rotation.eulerAngles;
					void snap(ref float a, float snap = 4f, float step = 45f) {
						var l = a % step;

						if(l <= snap)
							a -= l;
						else if(l >= step - snap)
							a += step - l;
					}
					snap(ref r.x);
					snap(ref r.y);
					snap(ref r.z);
					grabbedCamera.transformchain.offset.rotation = Quaternion.Euler(r.x, r.y, r.z);

					grabbedCamera.transformchain.Calculate();

					if(controller.triggerValue > 0.5f || (HookFPFCToggle.isInFPFC && Input.GetMouseButton(0)))
						return;
				}

				FinishCameraMove();
			}
		}

		private static void FinishCameraMove() {
			if(grabbedCamera == null) return;

			grabbedCamera.settings.targetPos = grabbedCamera.transformchain.offset.position;
			grabbedCamera.settings.targetRot = grabbedCamera.transformchain.offset.rotation.eulerAngles;

			grabbedCamera.settings.ApplyPositionAndRotation();

			grabbedCamera.worldCam.SetPreviewPositionAndSize(true);

			grabbedCamera.settings.Save();

			grabbedCamera = null;
		}
	}
}
