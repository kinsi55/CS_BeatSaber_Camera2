using IPA.Loader;
using System.Linq;

namespace Camera2.Utils {
	static class ModMapUtil {
		static bool isModCapable =
			PluginManager.EnabledPlugins.Any(x => x.Name == "MappingExtensions" || x.Name == "NoodleExtensions");

		static bool hasSongCore =
			PluginManager.EnabledPlugins.Any(x => x.Name == "SongCore"); // failsafe, Noodle / MapEx do require it themselves technically

		public static bool IsModdedMap(BeatmapKey beatmapKey) {
			if(!hasSongCore || !isModCapable)
				return false;

			return _IsModdedMap(beatmapKey);
		}

		// Seperate method so we dont throw if theres no Songcore
		static bool _IsModdedMap(BeatmapKey beatmapKey) {
			try {
				return SongCore.Collections.GetCustomLevelSongDifficultyData(beatmapKey)?
					.additionalDifficultyData._requirements.Any(x => x == "Mapping Extensions" || x == "Noodle Extensions") == true;
			} catch {
				return false;
			}
		}
	}
}
