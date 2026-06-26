using System.Diagnostics;
using Elements.Core;
using FrooxEngine;
using FrooxEngine.ProtoFlux;
using FrooxEngine.UIX;

namespace YAP;

public class Picker
{
    private readonly Slot _normRoot;
    private readonly Slot _searchRoot;
    private Util.MatchType _matchType = Util.MatchType.Components;
    private readonly UIBuilder _searchUi;
    private readonly TextField _searchField;
    private readonly FontCollection _fontCollection;

    // proxied from component selector
    private readonly ButtonEventHandler<string> _onAddPressed;
    private readonly ButtonEventHandler<string> _onGenericPressed;

    public Picker(Slot normRoot, Slot searchRoot, TextField searchField, ButtonEventHandler<string> onAddPressed, ButtonEventHandler<string> onGenericPressed)
    {
        _normRoot = normRoot;
        _searchRoot = searchRoot;
        _searchField = searchField;
        _onAddPressed = onAddPressed;
        _onGenericPressed = onGenericPressed;

        // setup ui style
        _searchUi = new UIBuilder(searchRoot);
        RadiantUI_Constants.SetupEditorStyle(_searchUi, extraPadding: true);
        _searchUi.Style.TextAlignment = Plugin.TextAlignment!.Value;
        _searchUi.Style.ButtonTextAlignment = Plugin.TextAlignment.Value;
        _searchUi.Style.MinHeight = Plugin.UseCustomResultSize!.Value ? Plugin.ResultSize!.Value : Plugin.ShowPath!.Value ? 64f : 32f;

        // only want the search xor normal selectors to be active
        BooleanValueDriver<bool> bvd = searchRoot.Parent.Parent.AttachComponent<BooleanValueDriver<bool>>();
        bvd.State.DriveFrom(searchRoot.ActiveSelf_Field);
        bvd.TargetField.Target = normRoot.ActiveSelf_Field;
        bvd.FalseValue.Value = true;

        _fontCollection = searchRoot.Parent.Parent.AttachComponent<FontCollection>();
        DynamicSpriteFont dynamicSpriteFont = searchRoot.Parent.Parent.AttachComponent<DynamicSpriteFont>();
        dynamicSpriteFont.AddSprite("circle", OfficialAssets.Graphics.UI.Circle.Black_Border.Circle_10pc, 1.25f);
        _fontCollection.FontSets.Add(searchRoot.World.RootSlot.GetComponent<FontChain>());
        _fontCollection.FontSets.Add(dynamicSpriteFont);
    }

    public void SwitchToNorm() => _searchRoot.World.RunSynchronously(() => _searchRoot.ActiveSelf = false);

    public void SwitchToSearch() => _searchRoot.World.RunSynchronously(() => _searchRoot.ActiveSelf = true);

    // data model event handlers (so others can use it too, but this code runs for picker owner)
    public void SearchTermChanged(SyncField<string> stringField)
    {
        _searchRoot.World.RunSynchronously(delegate
        {
            _searchRoot.DestroyChildren();

            string fieldValue = stringField.Value;
            if (fieldValue == null)
            {
                SwitchToNorm();
                return;
            }

            fieldValue = Plugin.SpaceGeneric!.Value && Plugin.MatchAlgorithm!.Value == MatchAlgo.Fzy ? fieldValue.Replace(' ', '<') : fieldValue;
            fieldValue = string.Concat(fieldValue.Where(c => !char.IsWhiteSpace(c)));
            fieldValue += new string('>', Math.Max(0, fieldValue.Aggregate(0, (d, c) => d + c switch { '<' => 1, '>' => -1, _ => 0 })));

            // split "base" part from generic part, keeps < delimiter
            string? fieldGeneric = null;
            var i = fieldValue.IndexOf('<', StringComparison.Ordinal);
            if (i != -1)
            {
                fieldGeneric = fieldValue[i..];
                fieldValue = fieldValue[..i];
                if (fieldGeneric == "<>")
                {
                    fieldGeneric = "<dummy>";
                }
            }

            float doubleTime = Plugin.SingleClick!.Value ? 0f : 0.35f;
            foreach (Util.TypeInfo typeInfo in Util.AlgorithmDelegate(fieldValue, _matchType, Plugin.SearchLimit!.Value))
            {
                bool isGeneric = typeInfo.Type.IsGenericTypeDefinition;
                colorX color = isGeneric ? RadiantUI_Constants.Sub.GREEN : RadiantUI_Constants.Sub.CYAN;
                ButtonEventHandler<string> pressed = isGeneric ? _onGenericPressed : _onAddPressed;
                string? label = isGeneric ? typeInfo.Type.GetNiceName() : typeInfo.Type.Name;
                long order = 0;
                string arg;
                string path = _matchType == Util.MatchType.ProtoFlux ? typeInfo.Category.Replace("ProtoFlux/Runtimes/Execution/Nodes/", "") : typeInfo.Category;

                Type? genericType = null;
                if (isGeneric)
                {
                    if (typeInfo.Category == null || typeInfo.Type.AssemblyQualifiedName == null) continue;

                    // TODO (maybe): this isn't robust, needs to match ComponentSelector.BuildUI behavior.
                    // works for all vanilla types, but I'm unsure if plugins break it
                    arg = Path.Combine(typeInfo.Category, typeInfo.Type.AssemblyQualifiedName!);

                    // try parsing if there's a <> as part of search
                    if (fieldGeneric != null)
                    {
                        Type? parsedGeneric = Util.ParseGenericReal(typeInfo.Type, fieldGeneric, _normRoot.World);
                        if (parsedGeneric != null)
                        {
                            color = RadiantUI_Constants.Sub.PURPLE;
                            pressed = _onAddPressed;
                            arg = _normRoot.World.Types.EncodeType(parsedGeneric);
                            label = typeInfo.Type.Name[..typeInfo.Type.Name.IndexOf('`')] + fieldGeneric;
                            order = -1024;
                            genericType = parsedGeneric.GetGenericArguments()[0];
                        }
                    }
                }
                else
                {
                    arg = _normRoot.World.Types.EncodeType(typeInfo.Type);
                }

                string baseLabel = $"<noparse={label.Length}>{label}";

                if (Plugin.ShowCircle!.Value)
                {
                    string circleColor = (genericType ?? typeInfo.Type).GetTypeColor().ToHexString();
                    baseLabel = $"<color={circleColor}><sprite name=\"circle\" tint=true></color>{baseLabel}";
                }

                if (Plugin.ShowPath!.Value)
                {
                    string newline = Plugin.PathNewLine!.Value ? "<br>" : "  ";
                    string pathColor = color.SetValue(1f).ToHexString();
                    baseLabel = $"{baseLabel}{newline}<color={pathColor}><size=62%><line-height=133%><nobr>[{path}]</closeall>";
                }

                Button button = _searchUi.Button(baseLabel, color, pressed, arg, doubleTime);
                button.Slot.OrderOffset = order;
                if (Plugin.ShowPath.Value)
                {
                    Text text = (Text)button.LabelTextField.Parent;
                    text.Font.Target = _fontCollection;
                    text.Size.Value = 24.44582f;
                }
            }
        });
    }

    // changes from -1 to >=0 when text field focused
    public void CaretPositionChanged(SyncField<int> intField)
    {
        if (intField.Value == -1 && string.IsNullOrWhiteSpace(_searchField.Text.Content))
        {
            SwitchToNorm();
        }
        else if (!_searchRoot.ActiveSelf)
        {
            SwitchToSearch();
        }
    }

    // I don't know of a better way to make the generic have proper switching
    // between the search and normal views without making my own timing thing.
    // I don't want to do that. this achieves the desired result.
    // I tried using a buttonrelay on a buttonvalueset, but the button delegates
    // for valueset are not exposed as sync delegates, so the game doesn't allow that
    public void GenericTypeChanged(SyncField<Type> typeField)
    {
        if (typeField.Value != null)
        {
            SwitchToNorm();
        }
    }

    // with the node browser, RootPath isn't initialized to ProtoFlux/Runtimes
    // until after SetupUI, so I can't patch it in SetupUI
    public void RootPathValueChanged(SyncField<string> stringField)
    {
        _matchType = stringField.Value?.StartsWith("ProtoFlux/Runtimes/") ?? false ? Util.MatchType.ProtoFlux : Util.MatchType.Components;
    }
}