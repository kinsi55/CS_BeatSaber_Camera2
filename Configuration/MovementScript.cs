using Camera2.Utils;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using UnityEngine;

namespace Camera2.Configuration {

#if DEBUG
	public
#endif
	class MovementScript {
		public enum MoveType {
			Linear,
			Eased
		}

		public class Frame {
			[JsonConverter(typeof(StringEnumConverter)), DefaultValue(MoveType.Linear)]
			public MoveType transition = MoveType.Linear;
			[JsonConverter(typeof(Vector3Converter))]
			public Vector3 position = Vector3.zero;

			[JsonIgnore]
			public Quaternion rotation = Quaternion.identity;
			[JsonConverter(typeof(Vector3Converter)), JsonProperty("rotation")]
			public Vector3 rotationEuler {
				get { return rotation.eulerAngles; }
				set { rotation = Quaternion.Euler(value); }
			}


			[DefaultValue(0f)]
			public float FOV = 0f;
			public float duration = 0f;
			public float holdTime = 0f;

			internal float startTime, transitionEndTime;
			internal Pose startPose;
			internal float startFOV;
		}

		[JsonProperty("syncToSong")]
		public bool syncToSong { get; private set; } = false;

		[JsonProperty("loop")]
		public bool loop { get; private set; } = true;

		public List<Frame> frames { get; private set; } = new List<Frame>();

		internal float scriptDuration;
		internal float finalFOV;

		void PrepareFrames() {
			var pose = Pose.identity;
			foreach(var frame in frames) {
				frame.startTime = scriptDuration;
				frame.transitionEndTime = scriptDuration + frame.duration;
				frame.startPose = pose;
				frame.startFOV = finalFOV;

				scriptDuration = frame.transitionEndTime + frame.holdTime;
				pose = new Pose(frame.position, frame.rotation);
				if(frame.FOV > 0)
					finalFOV = frame.FOV;
			}
		}

		public static MovementScript Load(string scriptPath) {
			var script = new MovementScript();

			var scriptContent = File.ReadAllText(scriptPath);
			// Not a Noodle movement script
			if(!scriptContent.Contains("Movements")) {
				JsonConvert.PopulateObject(scriptContent, script, JsonHelpers.leanDeserializeSettings);
			} else {
				// Camera Plus movement script, we need to convert it...
				dynamic camPlusScript = JObject.Parse(scriptContent.ToLowerInvariant());

				script.syncToSong = camPlusScript.activeinpausemenu != "true";

				foreach(dynamic movement in camPlusScript.movements) {
					script.frames.Add(new Frame() {
						position = new Vector3((float)movement.startpos.x, (float)movement.startpos.y, (float)movement.startpos.z),
						rotationEuler = new Vector3((float)movement.startrot.x, (float)movement.startrot.y, (float)movement.startrot.z),
						FOV = (float)(movement.startpos.fov ?? 0f)
					});

					script.frames.Add(new Frame() {
						position = new Vector3((float)movement.endpos.x, (float)movement.endpos.y, (float)movement.endpos.z),
						rotationEuler = new Vector3((float)movement.endrot.x, (float)movement.endrot.y, (float)movement.endrot.z),
						duration = movement.duration,
						holdTime = movement.delay,
						FOV = (float)(movement.endpos.fov ?? 0f),
						transition = movement.easetransition == "true" ? MoveType.Eased : MoveType.Linear
					});
				}

				File.Move(scriptPath, $"{scriptPath}.cameraPlusFormat");
				File.WriteAllText(scriptPath, JsonConvert.SerializeObject(script, Formatting.Indented, new JsonSerializerSettings() {
					DefaultValueHandling = DefaultValueHandling.Ignore
				}));
			}

			script.PrepareFrames();

			return script;
		}
	}
}
