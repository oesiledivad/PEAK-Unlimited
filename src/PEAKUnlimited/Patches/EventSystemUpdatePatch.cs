using HarmonyLib;
using PEAKUnlimited.Configuration;
using UnityEngine.EventSystems;

namespace PEAKUnlimited.Patches;

/// <summary>
/// The settings menu is drawn by ImGui, which the game's UI can't see, so a click on the menu also reached the game
/// button under it (like Host Game). While the menu is open the game's EventSystem doesn't run: the menu is modal.
/// DearImGuiInjection does the same, but only while its own cursor key is on, which this menu doesn't use.
/// </summary>
public class EventSystemUpdatePatch
{
    [HarmonyPatch(typeof(EventSystem), "Update")]
    [HarmonyPrefix]
    static bool Prefix() => !ModConfigurationUI.BlocksGameUI;
}
