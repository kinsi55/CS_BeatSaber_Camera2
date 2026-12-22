using UnityEngine;

namespace Camera2.Utils {
	// Apply the remaining offsets in a fixed order, without parenting to scene objects.
	class TransformChain {
		readonly Transform target;
		public Pose origin = Pose.identity;
		public Pose offset = Pose.identity;
		public Pose movement = Pose.identity;
		public bool absoluteOffset;

		Pose world;
		public Vector3 position => world.position;
		public Quaternion rotation => world.rotation;

		public TransformChain(Transform target) {
			this.target = target;
		}

		public void Calculate(bool fromOrigin = false) {
			var camera = origin;
			if(!fromOrigin)
				camera = absoluteOffset
					? new Pose(origin.position + offset.position, offset.rotation * origin.rotation)
					: offset.GetTransformedBy(origin);

			world = movement.GetTransformedBy(camera);
			target.SetPositionAndRotation(world.position, world.rotation);
		}

		public Pose ToOffset(Pose world) {
			// Dragging a positionable camera edits its offset in player space.
			var inverse = Quaternion.Inverse(origin.rotation);
			var cameraRotation = world.rotation * Quaternion.Inverse(movement.rotation);
			return new Pose(inverse * (world.position - origin.position - cameraRotation * movement.position),
				inverse * cameraRotation);
		}
	}
}
