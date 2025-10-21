using System.Reflection;
using Elements.Core;
using FrooxEngine;
using FrooxEngine.UIX;
using HarmonyLib;

namespace YAP;

[HarmonyPatch(typeof(ComponentSelector), "SetupUI")]
public static class Patch_SetupUI
{
    public static bool Prefix(ComponentSelector __instance, SyncRef<Slot> ____uiRoot, Sync<string> ____rootPath, SyncType ____genericType)
    {
        if (!Plugin.Enabled!.Value) return true;

        // delegates
        ButtonEventHandler<string>? onAddPressed = __instance.GetType()
                                                             .GetMethod("OnAddComponentPressed", BindingFlags.NonPublic | BindingFlags.Instance)?
                                                             .CreateDelegate(typeof(ButtonEventHandler<string>), __instance) as ButtonEventHandler<string>;
        ButtonEventHandler<string>? onGenericPressed = __instance.GetType()
                                                                 .GetMethod("OpenGenericTypesPressed", BindingFlags.NonPublic | BindingFlags.Instance)?
                                                                 .CreateDelegate(typeof(ButtonEventHandler<string>), __instance) as ButtonEventHandler<string>;
        // sanity
        if (onAddPressed == null || onGenericPressed == null)
        {
            Plugin.Log.LogError("Can't find methods for opening components/types!");
            return true;
        }

        // init
        UIBuilder ui = RadiantUI_Panel.SetupPanel(__instance.Slot, Plugin.SelectorTitle!.Value.AsLocaleKey(), Plugin.SelectorSize!.Value);
        RadiantUI_Constants.SetupEditorStyle(ui, extraPadding: true);
        ui.Style.TextAlignment = Alignment.MiddleLeft;
        ui.Style.ForceExpandHeight = false;

        // bar
        ui.VerticalLayout(8f, 8f);
        ui.HorizontalLayout(8f);
        ui.Style.MinHeight = Plugin.SearchSize!.Value;
        ui.Style.FlexibleWidth = 1f;
        TextField searchbar = ui.TextField(defaultText: null!, promptText: "<alpha=#77>Search...", parseRTF: false);
        searchbar.Editor.Target.FinishHandling.Value = TextEditor.FinishAction.NullOnWhitespace;
        ui.Style.FlexibleWidth = -1;
        ui.Style.MinWidth = 64f;

        // null button
        ui.Button("∅").Slot.AttachComponent<ButtonValueSet<string>>().TargetValue.Target = searchbar.Text.Content;

        ui.Style.MinWidth = -1;
        ui.Style.MinHeight = -1;
        ui.NestOut();
        ui.Style.FlexibleHeight = 1f;

        // overlap
        ui.OverlappingLayout();

        // search results
        ScrollRect scrollRect = ui.ScrollArea();
        Slot searchRoot = ui.Root;
        ui.VerticalLayout(8f);
        ui.FitContent(SizeFit.Disabled, SizeFit.MinSize);
        searchRoot.ActiveSelf = false;

        // normal browser
        ui.NestOut();
        ui.ScrollArea();
        ui.VerticalLayout(8f);
        ui.FitContent(SizeFit.Disabled, SizeFit.MinSize);
        ____uiRoot.Target = ui.Root;

        __instance.BuildUI(null!);

        // init picker class
        Picker picker = new Picker(____uiRoot, searchRoot, searchbar, onAddPressed, onGenericPressed);
        ____rootPath.OnValueChange += picker.RootPathValueChanged;

        // use data model events so that others can use the picker too.
        // I tested with WeakReferences and there is no need to manually unsubscribe.
        // the subscription dies with the component selector/picker class, so they do
        // in fact get properly GC'd
        searchbar.Text.CaretPosition.OnValueChange += picker.CaretPositionChanged;
        searchbar.Text.Content.OnValueChange += picker.SearchTermChanged;
        searchbar.Text.Content.Changed += _ => __instance.World.RunSynchronously(() => scrollRect.NormalizedPosition.Value = new float2());
        ____genericType.OnValueChange += picker.GenericTypeChanged;

        return false;
    }
}