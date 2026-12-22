using Camera2.Configuration;
using Camera2.Utils;
using System;
using System.Collections.Generic;
using System.IO;

namespace Camera2.Managers {

#if DEBUG
	public
#endif
	static class MovementScriptManager {
		public static Dictionary<string, MovementScript> movementScripts { get; private set; } = new Dictionary<string, MovementScript>();

		public static void LoadMovementScripts() {
			Directory.CreateDirectory(ConfigUtil.MovementScriptsDir);
			movementScripts.Clear();

			foreach(var path in Directory.EnumerateFiles(ConfigUtil.MovementScriptsDir, "*.json")) {
				try {
					var script = MovementScript.Load(path);
					if(script.frames.Count < 2)
						throw new Exception("Movement scripts must contain at least two keyframes");

					movementScripts[Path.GetFileNameWithoutExtension(path)] = script;
				} catch(Exception ex) {
					Plugin.Log.Error($"Failed to load movement script {Path.GetFileName(path)}");
					Plugin.Log.Error(ex);
				}
			}
		}
	}
}
