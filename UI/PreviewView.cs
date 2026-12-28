using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.ViewControllers;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Camera2.UI {
	class PreviewView : BSMLResourceViewController {
		public override string ResourceName => "Camera2.UI.Views.camPreview.bsml";
		[UIComponent("previewImage")] RawImage image = null;
		RenderTexture renderTexture;

		[UIAction("#post-parse")]
		private void Parsed() => OnEnable();
		void OnEnable() {
			if(image == null)
				return;

			renderTexture = new RenderTexture(Screen.width, Screen.height, 0);

			image.texture = renderTexture;

			var imageTransform = image.transform;
			imageTransform.localPosition = new Vector3(0, 0, -3.7f);
			imageTransform.localEulerAngles = new Vector3(10, 180, 180);

			StartCoroutine(CapturePreview());
		}

		void OnDisable() {
			if(image)
				image.texture = null;

			if(renderTexture != null) {
				renderTexture.Release();
				renderTexture = null;
			}
		}

		IEnumerator CapturePreview() {
			var endOfFrame = new WaitForEndOfFrame();
			while(isActiveAndEnabled) {
				yield return endOfFrame;
				if(renderTexture)
					ScreenCapture.CaptureScreenshotIntoRenderTexture(renderTexture);
				yield return null;
				yield return null;
			}
		}
	}
}
