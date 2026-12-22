using Camera2.HarmonyPatches;
using Camera2.Interfaces;
using Camera2.Utils;
using System;
using UnityEngine;

namespace Camera2.Configuration {
	class Settings_Follow360 : CameraSubSettings {
		public bool enabled = true;
		public float smoothing = 10f;
	}
}

namespace Camera2.Middlewares {
	class Follow360 {
		float currentRotateAmount;

		public void Reset() => currentRotateAmount = 0f;

		public Quaternion GetRotation(Configuration.CameraSettings settings) {
			var level = HookLevelRotation.Instance;
			if(!settings.Follow360.enabled || SceneUtil.isInMenu ||
				!HookLeveldata.is360Level || level == null || settings.type != Configuration.CameraType.Positionable) {
				currentRotateAmount = 0f;
				return Quaternion.identity;
			}

			var target = level.targetRotation;
			currentRotateAmount = Math.Abs(Mathf.DeltaAngle(currentRotateAmount, target)) > 0.3f
				? Mathf.LerpAngle(currentRotateAmount, target, Time.deltaTime * settings.Follow360.smoothing)
				: target;

			return Quaternion.Euler(0, currentRotateAmount, 0);
		}
	}
}
