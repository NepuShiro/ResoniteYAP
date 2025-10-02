using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.NET.Common;
using BepInExResoniteShim;
using BepisResoniteWrapper;
using Elements.Core;

namespace YAP;

[ResonitePlugin(PluginMetadata.GUID, PluginMetadata.NAME, PluginMetadata.VERSION, PluginMetadata.AUTHORS, PluginMetadata.REPOSITORY_URL)]
[BepInDependency(BepInExResoniteShim.PluginMetadata.GUID)]
public class Plugin : BasePlugin
{
    internal new static ManualLogSource Log = null!;

    internal static ConfigEntry<bool>? ShowPath;
    internal static ConfigEntry<Alignment>? TextAlignment;
    internal static ConfigEntry<bool>? ShowCircle;
    internal static ConfigEntry<bool>? SingleClick;
    internal static ConfigEntry<int>? SearchLimit;

    public override void Load()
    {
        Log = base.Log;
        
        ShowPath = Config.Bind("General", "ShowPath", false, "Show the path to the selected component.");
        TextAlignment = Config.Bind("General", "TextAlignment", Alignment.MiddleLeft, "Text alignment for search results.");
        ShowCircle = Config.Bind("General", "ShowCircle", false, "Show a circle colored by the component type in the search results.");
        SingleClick = Config.Bind("General", "SingleClick", false, "Use single click instead of double click for search results.");
        SearchLimit = Config.Bind("General", "SearchLimit", 50, new ConfigDescription("Amount of search results to show (5-200)", new AcceptableValueRange<int>(5, 200)));
        
        HarmonyInstance.PatchAll();
        ResoniteHooks.OnEngineReady += Util.InitLibrary;

        Log.LogInfo($"Plugin {PluginMetadata.GUID} is loaded!");
    }
}