using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Camera2.Behaviours {
	class PositionableCam : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler {
		private static readonly int MainTex = Shader.PropertyToID("_MainTex");

		public Cam2 cam { get; private set; }

		private MeshRenderer body;
		private GameObject camPreview;
		private Material viewMaterial;

		public void Awake() {
			DontDestroyOnLoad(gameObject);

			var model = new GameObject("Camera body");
			model.transform.SetParent(transform, false);
			model.AddComponent<MeshFilter>().sharedMesh = Plugin.CameraMesh;
			body = model.AddComponent<MeshRenderer>();
			body.sharedMaterial = Plugin.CameraMaterial;
			var bounds = Plugin.CameraMesh.bounds;
			var collider = model.AddComponent<BoxCollider>();
			collider.center = bounds.center;
			collider.size = bounds.size;

			camPreview = GameObject.CreatePrimitive(PrimitiveType.Quad);
			Destroy(camPreview.GetComponent<Collider>());
			camPreview.transform.parent = transform;

			viewMaterial = new Material(Plugin.Shader_VolumetricBlit);
			camPreview.GetComponent<MeshRenderer>().material = viewMaterial;
		}

		public void SetSource(Cam2 cam) {
			this.cam = cam;

			viewMaterial.SetTexture(MainTex, cam.renderTexture);
			SetPreviewPositionAndSize();
		}

		public void SetPreviewPositionAndSize(bool small = true) {
			var size = small ? cam.settings.previewScreenSize : Math.Min(cam.settings.previewScreenSize * 2f, 4);

			if(cam.UCamera.aspect > 1f) {
				camPreview.transform.localScale = new Vector3(size, size / cam.UCamera.aspect, 0);
			} else {
				camPreview.transform.localScale = new Vector3(size * cam.UCamera.aspect, size, 0);
			}

			bool below = cam.settings.worldCamUnderScreen;
			body.transform.localScale = below ? Vector3.one : Vector3.one * 0.5f;
			camPreview.transform.localPosition = new Vector3(0, below ? 0.15f + camPreview.transform.localScale.y / 2f : 0, -0.012f);
		}

		public void OnPointerClick(PointerEventData eventData) {
			if(!(eventData.currentInputModule is VRUIControls.VRInputModule))
				return;

			CamPositioner.BeingDragCamera(cam);
		}

		public void OnPointerEnter(PointerEventData eventData) {
			body.sharedMaterial = Plugin.CameraHoverMaterial;
		}

		public void OnPointerExit(PointerEventData eventData) {
			body.sharedMaterial = Plugin.CameraMaterial;
		}
	}
}
