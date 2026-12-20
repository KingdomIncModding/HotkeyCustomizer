using System;
using System.Linq;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using KingdomHotkeyCustomizer;
using TMPro;
using UnityEngine;

namespace HotkeyCustomizerConsumerSmoke
{
    internal static class HotbarRefreshChecks
    {
        static int formats;
        static void CountFormat() => formats++;

        internal static void Run(Action<bool, string> check)
        {
            var plugin = Chainloader.PluginInfos[HotkeyCustomizerPlugin.Id].Instance;
            var bindings = (ConfigEntry<string>[])AccessTools.Field(plugin.GetType(), "Bindings").GetValue(plugin);
            var bar = UnityEngine.Object.FindObjectsByType<BuildingHotbar>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();
            var items = (BuildingHotbarItem[])AccessTools.Field(typeof(BuildingHotbar), "Items").GetValue(bar);
            var item = items[0];
            var refresh = AccessTools.Method(typeof(BuildingHotbarItem), "Refresh");
            var label = (TMP_Text)AccessTools.Field(typeof(BuildingHotbarItem), "KeyLabel").GetValue(item);
            string original = bindings[0].Value;
            var counter = new Harmony("hotkeys.smoke.hotbar-format");
            var shortcutType = typeof(BuildingHotbar).Assembly.GetType("KingdomHotkeyCustomizer.BuildingShortcut");
            counter.Patch(AccessTools.PropertyGetter(shortcutType, "Display"), prefix: new HarmonyMethod(typeof(HotbarRefreshChecks), nameof(CountFormat)));
            try
            {
                bindings[0].Value = "Ctrl+F6"; refresh.Invoke(item, null);
                check(label.text == "Ctrl + F6", "Hotbar immediately displays a changed shortcut");
                formats = 0;
                for (int i = 0; i < 1000; i++) refresh.Invoke(item, null);
                check(formats == 0 && label.text == "Ctrl + F6", "One thousand unchanged hotbar refreshes do not reformat shortcuts");
                bindings[0].Value = "Ctrl+Shift+F6"; refresh.Invoke(item, null);
                check(label.text == "Ctrl + Shift + F6" && formats == 1, "Hotbar invalidates its cached label when only modifiers change");
                bindings[0].Value = ""; refresh.Invoke(item, null);
                check(label.text == "—", "Clearing a shortcut immediately restores the unassigned hotbar label");
            }
            finally { counter.UnpatchSelf(); bindings[0].Value = original; refresh.Invoke(item, null); }
        }
    }
}
