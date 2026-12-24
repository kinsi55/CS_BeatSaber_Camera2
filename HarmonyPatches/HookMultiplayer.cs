using Camera2.Managers;
using HarmonyLib;
using SessionManager = MultiplayerSessionManager<NetworkMessageType, BeatSaberConnectedPlayerManager, IBeatSaberConnectedPlayer, BeatSaberConnectedPlayer, BeatSaberPlayerIdentityPacketData>;

namespace Camera2.HarmonyPatches {
	[HarmonyPatch(typeof(SessionManager), nameof(SessionManager.UpdateConnectionState))]
	static class HookMultiplayer {
		public static BeatSaberMultiplayerSessionManager instance { get; private set; }
		static void Postfix(BeatSaberMultiplayerSessionManager __instance) {
#if DEBUG
			Plugin.Log.Info($"Multiplayer connection state changed. Connected: {__instance.isConnected}");
#endif
			instance = __instance;
			ScenesManager.ActiveSceneChanged();
		}
	}

	[HarmonyPatch(typeof(MultiplayerSpectatorController), nameof(MultiplayerSpectatorController.Start))]
	static class HookMultiplayerSpectatorController {
		private static MultiplayerSpectatorController _instance;
		public static MultiplayerSpectatorController instance => _instance == null || !_instance.isActiveAndEnabled ? null : _instance;
		static void Postfix(MultiplayerSpectatorController __instance) {
#if DEBUG
			Plugin.Log.Info($"MultiplayerSpectatorController.Start()");
#endif
			_instance = __instance;
			ScenesManager.ActiveSceneChanged();
		}
	}
}
