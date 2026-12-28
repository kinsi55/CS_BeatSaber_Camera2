using BeatSaberMarkupLanguage.Attributes;
using UnityEngine;

namespace Camera2.UI {
	partial class SettingsView {
		static LIV.SDK.Unity.SDKRender LivRender => LivStaticWrapper.isActive ? LivStaticWrapper._liv.render : null;

		[UIAction("CopyFromLiv")]
		void CopyFromLiv() {
			var render = LivRender;
			if(render == null) {
				Plugin.Log.Warn("Start LIV capture before copying its camera.");
				return;
			}

			// The cloned camera can track the HMD between LIV renders.
			var pose = render.inputFrame.pose;
			LIV.SDK.Unity.SDKUtils.GetCameraPositionAndRotation(pose, render.localToWorldMatrix, out var position, out var rotation);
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
	}
}
