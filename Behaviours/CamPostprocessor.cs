using Camera2.Interfaces;
using UnityEngine;

namespace Camera2.Behaviours {
	class Settings_PostProcessing : CameraSubSettings {
		public float transparencyThreshold = 0f;

		private bool _forceDepthTexture = false;
		public bool forceDepthTexture {
			get => _forceDepthTexture;
			set {
				_forceDepthTexture = value;
				if(settings.isLoaded)
					settings.cam.UpdateDepthTextureActive();
			}
		}
	}

	class CamPostProcessor : MonoBehaviour {
		static readonly int Threshold = Shader.PropertyToID("_Threshold");
		static readonly int HasDepth = Shader.PropertyToID("_HasDepth");

		Cam2 cam;

		public void Init(Cam2 cam) {
			this.cam = cam;
		}

		void OnRenderImage(RenderTexture source, RenderTexture dest) {
			var key = Plugin.ShaderMat_LuminanceKey;
			if(enabled && key) {
				key.SetFloat(Threshold, cam.settings.PostProcessing.transparencyThreshold);
				key.SetFloat(HasDepth, cam.UCamera.depthTextureMode != DepthTextureMode.None ? 1 : 0);

				if(cam.isCurrentlySelectedInSettings) {
					var temp = RenderTexture.GetTemporary(source.descriptor);
					Graphics.Blit(source, temp, key);
					Graphics.Blit(temp, dest, Plugin.ShaderMat_Outline);
					RenderTexture.ReleaseTemporary(temp);
				} else {
					Graphics.Blit(source, dest, key);
				}
			} else {
				Graphics.Blit(source, dest);
			}

			Middlewares.VMCAvatar.Send(cam);
		}
	}
}
