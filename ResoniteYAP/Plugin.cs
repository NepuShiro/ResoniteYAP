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

    internal static ConfigEntry<bool>? Enabled;
    internal static ConfigEntry<bool>? SingleClick;
    internal static ConfigEntry<int>? SearchLimit;
    internal static ConfigEntry<MatchAlgo>? MatchAlgorithm;
    internal static ConfigEntry<bool>? SpaceGeneric;
    
    internal static ConfigEntry<string>? SelectorTitle;

    internal static ConfigEntry<float2>? SelectorSize;
    internal static ConfigEntry<Alignment>? TextAlignment;
    internal static ConfigEntry<float>? SearchSize;
    internal static ConfigEntry<bool>? UseCustomResultSize;
    internal static ConfigEntry<float>? ResultSize;

    internal static ConfigEntry<bool>? ShowCircle;
    internal static ConfigEntry<bool>? ShowPath;
    internal static ConfigEntry<bool>? PathNewLine;

    public override void Load()
    {
        Log = base.Log;

        Enabled = Config.Bind("General", "Enabled", true, "Enable the search in the component selector.");
        SingleClick = Config.Bind("General", "Single Click", false, "Use single click instead of double click for search results.");
        SearchLimit = Config.Bind("General", "Search Limit", 50, new ConfigDescription("Amount of search results to show (5-200)", new AcceptableValueRange<int>(5, 200)));
        MatchAlgorithm = Config.Bind("General", "Algorithm", MatchAlgo.Fzy, "Algorithm to use for matching search terms.");
        SpaceGeneric = Config.Bind("General", "Space Generic", false, "Use space for opening generics (Fzy only)");

        SelectorTitle = Config.Bind("General", "Selector Title", "ComponentSelector.Title", "Title of the component selector.");

        SelectorSize = Config.Bind("Layout", "Selector Size", new float2(640f, 1200f), "Size of the component selector.");
        TextAlignment = Config.Bind("Layout", "Text Alignment", Alignment.MiddleLeft, "Text alignment for search results.");
        SearchSize = Config.Bind("Layout", "Search Size", 64f, "Size of the search bar.");
        UseCustomResultSize = Config.Bind("Layout", "Use Custom Result Size", false, "Use custom result size instead of the default.");
        ResultSize = Config.Bind("Layout", "Custom Result Size", 64f, "Size of the search results.");

        ShowCircle = Config.Bind("Display", "Show Circle", false, "Show a circle colored by the component type in the search results.");
        ShowPath = Config.Bind("Display", "Show Path", false, "Show the path to the selected component.");
        PathNewLine = Config.Bind("Display", "Path Newline", true, "Use a newline for the path.");

        MatchAlgorithm.SettingChanged += (_, _) => Util.AlgorithmDelegate = MatchAlgorithm.Value switch
        {
            MatchAlgo.CherryPick => Util.FindMatchesCherryPick,
            _                    => Util.FindMatchesFzy,
        };
        ResoniteHooks.OnEngineReady += Util.InitLibrary;

        HarmonyInstance.PatchAll();

        Log.LogInfo($"Plugin {PluginMetadata.GUID} is loaded!");
    }
}