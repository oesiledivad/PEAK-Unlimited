using BepInEx.Logging;
using HarmonyLib;
using PEAKUnlimited.Util.Debugging;

namespace PEAKUnlimited.Patches.Voice;

/// <summary>
/// PEAK's voice mixer has 4 groups. AssignMixerGroup returns 255 once all of them are taken (the 5th remote player,
/// so lobbies of 6 or more), and CharacterVoiceHandler.Start then throws in GetMixerGroup: that player's voice skips
/// the voice mixer and never gets their volume slider applied. When that happens, put them in a shared group instead.
/// Sharing is safe: the per-group "VoiceNEffects" parameter is written in Start but never read by the game.
/// </summary>
public class PlayerHandlerAssignMixerGroupPatch
{
    private const byte NoFreeGroup = 255;
    private const int GroupCount = 4;

    [HarmonyPatch(typeof(PlayerHandler), nameof(PlayerHandler.AssignMixerGroup))]
    [HarmonyPostfix]
    static void Postfix(ref byte __result, Character character)
    {
        if (__result != NoFreeGroup || !Plugin.ConfigurationHandler.ConfigVoiceFix.Value || character == null) return;

        int actor = character.photonView != null && character.photonView.Owner != null ? character.photonView.Owner.ActorNumber : 0;
        __result = (byte)(actor % GroupCount);
        UnlimitedLogger.GetInstance().DebugMessage(LogLevel.Info, DebugLogType.AudioSliderLogic,
            $"All voice groups in use; {character.characterName} shares voice group {__result + 1}");
    }
}
