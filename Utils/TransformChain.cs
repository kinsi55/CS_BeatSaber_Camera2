using UnityEngine;

namespace Camera2.Utils {
	// Apply the remaining offsets in a fixed order, without parenting to scene objects.
	class TransformChain {
		readonly Transform target;
		public Transform playerSpace;
		public Pose origin = Pose.identity;
		public Pose offset = Pose.identity;
		public Pose movement = Pose.identity;
		public bool absoluteOffset;

		bool fromOrigin;
		Pose worldOrigin => playerSpace == null ? origin : origin.GetTransformedBy(playerSpace);
		Pose world;
		public Vector3 position => world.position;
		public Quaternion rotation => world.rotation;

		public TransformChain(Transform target) {
			this.target = target;
		}

		public void Calculate(bool fromOrigin) {
			this.fromOrigin = fromOrigin;
			world = CalculatePose();
			target.SetPositionAndRotation(world.position, world.rotation);
		}

		public Pose CalculatePose(bool includePlayerSpace = true) {
			var camera = includePlayerSpace ? worldOrigin : origin;
			if(!fromOrigin)
				camera = absoluteOffset
					? new Pose(camera.position + offset.position, offset.rotation * camera.rotation)
					: offset.GetTransformedBy(camera);

			return movement.GetTransformedBy(camera);
		}

		public Pose ToOffset(Pose world) {
			// Dragging a positionable camera edits its offset in player space.
			var start = worldOrigin;
			var inverse = Quaternion.Inverse(start.rotation);
			var cameraRotation = world.rotation * Quaternion.Inverse(movement.rotation);
			return new Pose(inverse * (world.position - start.position - cameraRotation * movement.position),
				inverse * cameraRotation);
		}
	}
}
