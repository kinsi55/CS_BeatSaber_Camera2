using BeatSaberMarkupLanguage.Attributes;
using HMUI;
using System.Collections;
using UnityEngine;
using VRUIControls;

namespace Camera2.UI {
	partial class SettingsView {
		[UIComponent("alignment")] ModalView alignment = null;
		[UIComponent("importLiv")] UnityEngine.UI.Button importLiv = null;
		[UIComponent("calibrationText")] CurvedTextMeshPro calibrationText = null;
		[UIComponent("applyCalibration")] UnityEngine.UI.Button applyCalibration = null;

		Coroutine calibration;
		GameObject calibrationMarker;
		Pose calibratedPose;
		float calibratedFov;

		static LIV.SDK.Unity.SDKRender LivRender => LivStaticWrapper.isActive ? LivStaticWrapper._livService.render : null;

		[UIAction("PrepareAlignment")]
		void PrepareAlignment() => importLiv.interactable = LivRender != null;

		[UIAction("CopyFromLiv")]
		void CopyFromLiv() {
			var render = LivRender;
			if(render == null) {
				Plugin.Log.Warn("Start LIV capture before copying its camera.");
				return;
			}

			// The cloned camera can track the HMD between LIV renders.
			var pose = render.inputFrame.pose;
			LIV.SDK.Unity.SDKUtils.GetCameraPositionAndRotation(pose.localPosition, pose.localRotation, render.localToWorldMatrix, out var position, out var rotation);
			ApplyCameraPose(new Pose(position, rotation), pose.verticalFieldOfView);
		}

		void ApplyCameraPose(Pose worldPose, float fov) {
			var offset = cam.transformchain.ToOffset(worldPose);
			cam.settings.targetPos = offset.position;
			cam.settings.targetRot = offset.rotation.eulerAngles;
			cam.settings.FOV = fov;
			cam.settings.ApplyPositionAndRotation();
			cam.settings.Save();
			NotifyPropertyChanged(nameof(FOV));
		}

		[UIAction("StartCalibration")]
		void StartCalibration() {
			alignment.Hide(false, null);
			applyCalibration.interactable = false;
			var controller = FindFirstObjectByType<VRPointer>()?.lastSelectedVrController;
			if(!controller || controller.mouseMode) {
				calibrationText.text = "Open calibration with a tracked VR controller.";
				return;
			}
			if(cam.settings.orthographic) {
				calibrationText.text = "Turn off orthographic projection before calibrating.";
				return;
			}
			calibrationMarker = new GameObject("Calibration point");
			calibrationMarker.transform.SetParent(controller.transform, false);
			calibrationMarker.AddComponent<MeshFilter>().sharedMesh = Plugin.CalibrationMarkerMesh;
			calibrationMarker.AddComponent<MeshRenderer>().sharedMaterial = Plugin.CalibrationMarkerMaterial;
			calibration = StartCoroutine(CaptureCorners(controller));
		}

		void OnDisable() => CancelCalibration();

		[UIAction("CancelCalibration")]
		void CancelCalibration() {
			if(calibration == null)
				return;

			StopCoroutine(calibration);
			FinishCalibration();
		}

		void FinishCalibration() {
			calibration = null;
			Destroy(calibrationMarker);
			calibrationMarker = null;
		}

		[UIAction("ApplyCalibration")]
		void ApplyCalibration() => ApplyCameraPose(calibratedPose, calibratedFov);

		IEnumerator CaptureCorners(VRController controller) {
			var audio = FindFirstObjectByType<BasicUIAudioManager>();
			string[] steps = {
				"Close to the <b>camera lens</b> without touching it",
				"At the <b>Top Right</b> of the camera feed",
				"At the <b>Bottom Left</b> of the camera feed",
				"At the <b>Top Left</b> of the camera feed"
			};
			var points = new Vector3[steps.Length];
			var aspect = cam.UCamera.aspect;
			for(int i = 0; i < steps.Length; i++) {
				var text = $"Use an unmirrored {aspect:0.00}:1 feed.\n" +
					"Align the white dot and press the same trigger.\n" +
					"Stand well back for the corners.";
				for(int j = 0; j < steps.Length; j++) {
					var color = j == i ? "#55DDFF" : j < i ? "#80CE91" : "#BBBBBB";
					text += $"\n<color={color}>{j + 1}. {steps[j]}</color>";
				}
				calibrationText.text = text;

				// Require a release after opening the modal and between samples.
				while(controller.triggerValue > 0.2f)
					yield return null;
				// EasyOffset updates the transform without setting VRController.poseValid.
				while(controller.triggerValue < 0.8f)
					yield return null;
				points[i] = controller.position;
				audio?.HandleButtonClickEvent();
			}

			while(controller.triggerValue > 0.2f)
				yield return null;
			FinishCalibration();
			if(!TryCalibrate(points[0], points[1], points[2], points[3], aspect, out calibratedPose, out calibratedFov)) {
				calibrationText.text = "Couldn't fit the corners. Check the feed is unmirrored, then cancel and try again.";
				yield break;
			}
			calibrationText.text = $"Calibration complete\n\nVertical FOV {calibratedFov:0.0}°\n\nApply to save the new position, rotation and FOV.";
			applyCalibration.interactable = true;
		}

		internal static bool TryCalibrate(Vector3 lens, Vector3 topRight, Vector3 bottomLeft, Vector3 topLeft,
			float aspect, out Pose pose, out float fov) {
			pose = Pose.identity;
			var tr = (topRight - lens).normalized;
			var bl = (bottomLeft - lens).normalized;
			var tl = (topLeft - lens).normalized;

			// Opposite corner rays bisect the view, even at different sampling distances.
			var forward = (tr + bl).normalized;
			var up = Vector3.Cross(forward, tr - tl).normalized;
			float halfDiagonal = Vector3.Angle(tr, bl) * 0.5f * Mathf.Deg2Rad;
			fov = 2 * Mathf.Atan(Mathf.Tan(halfDiagonal) / Mathf.Sqrt(1 + aspect * aspect)) * Mathf.Rad2Deg;
			if(fov < 3 || fov > 140 || Vector3.Dot(tr, up) <= 0 || Vector3.Dot(tl, forward) <= 0)
				return false;

			pose = new Pose(lens, Quaternion.LookRotation(forward, up));
			return true;
		}
	}
}
