using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The appearance screen: the category row, sliders, named colors, style grids, voice, and its action buttons.
    /// </summary>
    public static partial class KnownScreens
    {
        // The categories are icon buttons whose hover texts name them: the game's words, read
        // from its hints, with the game's own English for a text it left empty ("Markings" for
        // the seventh, v1.5.7).
        private static readonly (string Hint, string English)[] FaceGenTabs =
        {
            ("BodyHint", "Body"), ("FaceHint", "Face"), ("EyesHint", "Eyes"), ("NoseHint", "Nose"),
            ("MouthHint", "Mouth"), ("HairHint", "Hair"), ("TaintHint", "Markings"),
        };

        /// <summary>The live "which appearance tab am I on" line ("Hair, 6 of 7").</summary>
        internal static string? ComposeFaceGenTab(object viewModel, Services.LogService log)
        {
            int tab = ReflectionAccess.ReadProperty<int>(viewModel, "Tab", log);
            if (tab < 0 || tab >= FaceGenTabs.Length)
            {
                return null;
            }

            return $"{FaceGenHintWord(viewModel, FaceGenTabs[tab].Hint, FaceGenTabs[tab].English, log)}, {Services.RowWords.Position(tab + 1, FaceGenTabs.Length)}";
        }

        /// <summary>
        /// The words of one of the screen's icon buttons: its hover text, read again on every
        /// call, or the game's English where the text is empty.
        /// </summary>
        private static string FaceGenHintWord(object viewModel, string hintProperty, string english, Services.LogService log)
        {
            string? text = ReflectionAccess.ReadPropertyAsText(viewModel, hintProperty + ".HintText", log);
            return string.IsNullOrWhiteSpace(text) ? english : text!;
        }

        private sealed class FaceGenRow
        {
            public FaceGenRow(
                Func<string> text,
                Func<int, string?>? adjust = null,
                Action? activate = null,
                Func<bool>? disabled = null)
            {
                Text = text;
                Adjust = adjust;
                Activate = activate;
                Disabled = disabled;
            }

            public Func<string> Text { get; }

            public Func<int, string?>? Adjust { get; }

            public Action? Activate { get; }

            public Func<bool>? Disabled { get; }
        }

        /// <summary>
        /// The appearance screen (movie 'FaceGen'; the character-creation stage and the
        /// map's V screen share this ViewModel through the same BodyGeneratorView).
        /// Row one is the CATEGORY ROW (user design): it reads "Hair, 6 of 7" and
        /// Left/Right ON IT switch tabs — the same switch Tab/Shift+Tab perform. Below
        /// it come the active tab's rows in the screen's order, all read and written live:
        /// gender, race, the color selectors (named via the ARGB palette classifier), the
        /// pickers (Space on the voice plays the sample), the tab's named sliders ("Nose
        /// Width: 40 percent, medium"), style grids as honest positions ("Hair style: 3 of
        /// 12" — the game gives styles no names), and the screen's column of buttons.
        /// Slider Value setters apply changes themselves (decompile-verified, the
        /// Options auto-commit pattern); grids select via the item's own ExecuteAction.
        /// </summary>
        internal static ListSource? CreateFaceGenSource(object viewModel, Services.LogService log)
        {
            // The engine's eye color is a nameless 0..1 gradient offset (no palette
            // exists anywhere — MBBodyProperties has hair/skin/tattoo gradients only):
            // speak the percent alone, since a "medium" band on a color reads like a
            // size. Identified by its deform key (-12, verified v1.4.8).
            const int EyeColorKeyNo = -12;

            string DescribeProperty(object item, bool forceDiscrete)
            {
                float value = ReflectionAccess.ReadProperty<float>(item, "Value", log);
                float min = ReflectionAccess.ReadProperty<float>(item, "Min", log);
                float max = ReflectionAccess.ReadProperty<float>(item, "Max", log);
                bool discrete = forceDiscrete
                    || ReflectionAccess.ReadProperty<bool>(item, "IsDiscrete", log);
                bool includeBand = ReflectionAccess.ReadProperty<int>(item, "KeyNo", log) != EyeColorKeyNo;
                return Services.AppearanceComposer.DescribeSliderValue(value, min, max, discrete, includeBand);
            }

            string? AdjustProperty(object item, int direction, bool forceDiscrete)
            {
                float min = ReflectionAccess.ReadProperty<float>(item, "Min", log);
                float max = ReflectionAccess.ReadProperty<float>(item, "Max", log);
                bool discrete = forceDiscrete
                    || ReflectionAccess.ReadProperty<bool>(item, "IsDiscrete", log);
                float value = ReflectionAccess.ReadProperty<float>(item, "Value", log);
                float step = discrete ? 1f : (max - min) / 20f;
                float target = Math.Max(min, Math.Min(max, value + direction * step));
                if (discrete)
                {
                    target = (float)Math.Round(target);
                }

                ReflectionAccess.WriteProperty(item, "Value", target, log);
                return DescribeProperty(item, forceDiscrete);
            }

            // The game's names of its sliders end in a colon of their own ("Eye Size:").
            FaceGenRow SliderRow(object item, Action? activate = null, bool forceDiscrete = false)
            {
                return new FaceGenRow(
                    text: () => Services.LabelValue.Join(
                        ReflectionAccess.ReadProperty<string>(item, "Name", log) ?? "Slider",
                        DescribeProperty(item, forceDiscrete)),
                    adjust: direction => AdjustProperty(item, direction, forceDiscrete),
                    activate: activate,
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsEnabled", log));
            }

            uint[] ReadPalette(string paletteField)
            {
                if (!(ReflectionAccess.ReadProperty<object>(viewModel, paletteField, log)
                    is System.Collections.IList raw))
                {
                    return new uint[0];
                }

                var palette = new List<uint>(raw.Count);
                foreach (object? entry in raw)
                {
                    try
                    {
                        palette.Add(Convert.ToUInt32(entry));
                    }
                    catch (Exception exception)
                    {
                        log.Error("Palette color read failed.", exception);
                    }
                }

                return palette.ToArray();
            }

            string SelectorText(string label, string selectorProperty, string? paletteField)
            {
                object? selector = ReflectionAccess.ReadProperty<object>(viewModel, selectorProperty, log);
                int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", log);
                int count = ReflectionAccess.ReadProperty<object>(selector, "ItemList", log)
                    is System.Collections.IList items ? items.Count : 0;
                string descriptor = string.Empty;
                if (paletteField != null)
                {
                    // Palette-aware naming: gradient palettes hold many near-identical
                    // shades, so duplicates read as "black, shade 2 of 4".
                    descriptor = Services.ColorNameClassifier.DescribeWithinPalette(
                        ReadPalette(paletteField), index);
                }
                else if (selector != null
                    && ReflectionAccess.ReadProperty<object>(selector, "SelectedItem", log) is object selected)
                {
                    descriptor = ReflectionAccess.ReadProperty<string>(selected, "StringItem", log) ?? string.Empty;
                }

                string valuePart = string.IsNullOrWhiteSpace(descriptor) ? string.Empty : $"{descriptor}, ";
                return Services.LabelValue.Join(label, $"{valuePart}{index + 1} of {count}");
            }

            FaceGenRow SelectorRow(string label, string selectorProperty, string? paletteField)
            {
                return new FaceGenRow(
                    text: () => SelectorText(label, selectorProperty, paletteField),
                    adjust: direction =>
                    {
                        object? selector = ReflectionAccess.ReadProperty<object>(viewModel, selectorProperty, log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                        return SelectorText(label, selectorProperty, paletteField);
                    });
            }

            string GridText(string label, string listProperty)
            {
                if (!(ReflectionAccess.ReadProperty<object>(viewModel, listProperty, log)
                    is System.Collections.IList items) || items.Count == 0)
                {
                    return $"{label}: none";
                }

                int selected = -1;
                for (int i = 0; i < items.Count; i++)
                {
                    if (ReflectionAccess.ReadProperty<bool>(items[i], "IsSelected", log))
                    {
                        selected = i;
                        break;
                    }
                }

                return $"{label}: {(selected < 0 ? "none" : (selected + 1).ToString())} of {items.Count}";
            }

            FaceGenRow GridRow(string label, string listProperty)
            {
                return new FaceGenRow(
                    text: () => GridText(label, listProperty),
                    adjust: direction =>
                    {
                        if (!(ReflectionAccess.ReadProperty<object>(viewModel, listProperty, log)
                            is System.Collections.IList items) || items.Count == 0)
                        {
                            return null;
                        }

                        int selected = -1;
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (ReflectionAccess.ReadProperty<bool>(items[i], "IsSelected", log))
                            {
                                selected = i;
                                break;
                            }
                        }

                        int target = Math.Max(0, Math.Min(items.Count - 1, selected < 0 ? 0 : selected + direction));
                        ReflectionAccess.InvokeParameterlessMethod(items[target], "ExecuteAction", log);
                        return GridText(label, listProperty);
                    });
            }

            void AddSliders(List<FaceGenRow> rows, string listProperty)
            {
                if (ReflectionAccess.ReadProperty<object>(viewModel, listProperty, log) is System.Collections.IList sliders)
                {
                    foreach (object? slider in sliders)
                    {
                        if (slider != null)
                        {
                            rows.Add(SliderRow(slider));
                        }
                    }
                }
            }

            // A picker of options: the voice, the skin type, the eyebrows, the teeth. The game
            // builds them with the short constructor, whose stepped mark DEFAULTS TO FALSE
            // (verified v1.4.8: field round 38 heard the voice as percentages), so they are
            // forced to options here. Space on the voice plays its sample.
            void AddPicker(List<FaceGenRow> rows, string property, string? spaceMethod)
            {
                if (ReflectionAccess.ReadProperty<object>(viewModel, property, log) is object picker)
                {
                    rows.Add(SliderRow(
                        picker,
                        spaceMethod == null
                            ? null
                            : () => ReflectionAccess.InvokeParameterlessMethod(viewModel, spaceMethod, log),
                        forceDiscrete: true));
                }
            }

            // A button that is a toggle says "selected" while it is on, as its look shows.
            FaceGenRow ButtonRow(string hint, string english, string method, string? enabledProperty = null, string? onProperty = null)
            {
                return new FaceGenRow(
                    text: () => onProperty != null && ReflectionAccess.ReadProperty<bool>(viewModel, onProperty, log)
                        ? $"{FaceGenHintWord(viewModel, hint, english, log)}, {Services.RowWords.Selected()}"
                        : FaceGenHintWord(viewModel, hint, english, log),
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log),
                    disabled: enabledProperty == null
                        ? null
                        : () => !ReflectionAccess.ReadProperty<bool>(viewModel, enabledProperty, log));
            }

            List<FaceGenRow> BuildRows()
            {
                var rows = new List<FaceGenRow>();
                int tab = ReflectionAccess.ReadProperty<int>(viewModel, "Tab", log);

                // The category row (user design): the tab selector lives ON the list,
                // right under the header — Left/Right here switch categories.
                rows.Add(new FaceGenRow(
                    text: () => ComposeFaceGenTab(viewModel, log) ?? Services.ShortWords.Category(),
                    adjust: direction =>
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, direction > 0 ? "SelectNextTab" : "SelectPreviousTab", log);

                        // A category that turned is said by the engine, as after the game's
                        // own keys (TabChangeProperty). Where the game keeps one open alone,
                        // none turns, and it is read again.
                        return ReflectionAccess.ReadProperty<int>(viewModel, "Tab", log) == tab
                            ? ComposeFaceGenTab(viewModel, log)
                            : null;
                    }));

                // Each category's rows as its layout file shows them (FaceGenBody.xml and the
                // others, game version 1.5.7), in its order: a picker or a color first, then the
                // sliders or the styles. The eyebrows stand under Eyes on the screen, though the
                // game's own number for them points to Mouth. What the layout hides is left out:
                // the gender where the game does not let it change, as on the map; a female
                // figure's beards; the game's lists of sliders under Hair and Markings, and its
                // Flip Hair, which no layout shows.
                switch (tab)
                {
                    case 0:
                        if (ReflectionAccess.ReadProperty<bool>(viewModel, "CanChangeGender", log))
                        {
                            rows.Add(new FaceGenRow(
                                text: () => Services.LabelValue.Join(
                                    ReflectionAccess.ReadProperty<string>(viewModel, "GenderLbl", log) ?? "Gender",
                                    ReflectionAccess.ReadProperty<int>(viewModel, "SelectedGender", log) != 0 ? "female" : "male"),
                                adjust: _ =>
                                {
                                    int current = ReflectionAccess.ReadProperty<int>(viewModel, "SelectedGender", log);
                                    ReflectionAccess.WriteProperty(viewModel, "SelectedGender", current == 0 ? 1 : 0, log);
                                    return ReflectionAccess.ReadProperty<int>(viewModel, "SelectedGender", log) != 0
                                        ? "female" : "male";
                                }));
                        }

                        if (ReflectionAccess.ReadProperty<bool>(viewModel, "CanChangeRace", log))
                        {
                            rows.Add(SelectorRow(
                                ReflectionAccess.ReadProperty<string>(viewModel, "RaceLbl", log) ?? "Race",
                                "RaceSelector", null));
                        }

                        rows.Add(SelectorRow(
                            ReflectionAccess.ReadProperty<string>(viewModel, "SkinColorLbl", log) ?? "Skin color",
                            "SkinColorSelector", "_skinColors"));
                        AddPicker(rows, "SoundPreset", "ExecuteHearCurrentVoiceSample");
                        AddSliders(rows, "BodyProperties");
                        break;
                    case 1:
                        AddPicker(rows, "FaceTypes", null);
                        AddSliders(rows, "FaceProperties");
                        break;
                    case 2:
                        AddPicker(rows, "EyebrowTypes", null);
                        AddSliders(rows, "EyesProperties");
                        break;
                    case 3:
                        AddSliders(rows, "NoseProperties");
                        break;
                    case 4:
                        AddPicker(rows, "TeethTypes", null);
                        AddSliders(rows, "MouthProperties");
                        break;
                    case 5:
                        rows.Add(SelectorRow("Hair color", "HairColorSelector", "_hairColors"));
                        rows.Add(GridRow("Hair style", "HairTypes"));
                        if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsFemale", log)
                            && ReflectionAccess.ReadProperty<object>(viewModel, "BeardTypes", log)
                                is System.Collections.IList beards && beards.Count > 0)
                        {
                            rows.Add(GridRow("Beard style", "BeardTypes"));
                        }

                        break;
                    case 6:
                        rows.Add(SelectorRow("Tattoo color", "TattooColorSelector", "_tattooColors"));
                        rows.Add(GridRow("Tattoo style", "TaintTypes"));
                        break;
                }

                // The screen's column of buttons, top to bottom. It shows Randomize All and
                // Reset All only while every category is open: a barber opens Hair alone.
                bool allOpen = ReflectionAccess.ReadProperty<bool>(viewModel, "AreAllTabsEnabled", log);
                rows.Add(ButtonRow("RandomizeHint", "Randomize", "ExecuteRandomize"));
                if (allOpen)
                {
                    rows.Add(ButtonRow("RandomizeAllHint", "Randomize All", "ExecuteRandomizeAll"));
                }

                rows.Add(ButtonRow("ResetHint", "Reset", "ExecuteReset"));
                if (allOpen)
                {
                    rows.Add(ButtonRow("ResetAllHint", "Reset All", "ExecuteResetAll"));
                }

                rows.Add(ButtonRow("UndoHint", "Undo", "ExecuteUndo", "IsUndoEnabled"));
                rows.Add(ButtonRow("RedoHint", "Redo", "ExecuteRedo", "IsRedoEnabled"));
                // Change Clothing is a toggle whose look shows the figure dressed (its IsSelected
                // bound to IsDressed, FaceGen prefab, v1.5.7). The owner's ruling on Q47.
                rows.Add(ButtonRow("ClothHint", "Change Clothing", "ExecuteChangeClothing", onProperty: "IsDressed"));
                return rows;
            }

            return new ListSource(
                count: () => BuildRows().Count,
                textAt: index =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Text() : Services.FallbackNames.UnnamedItem();
                },
                isDisabledAt: index =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count && rows[index].Disabled?.Invoke() == true;
                },
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var rows = BuildRows();
                    if (index >= 0 && index < rows.Count)
                    {
                        rows[index].Activate?.Invoke();
                    }
                },
                itemAt: _ => null,
                adjustAt: (index, direction) =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Adjust?.Invoke(direction) : null;
                });
        }

        /// <summary>The appearance screen: the category row, sliders, named colors, style grids, voice, and its action buttons.</summary>
        private static void RegisterAppearance(ScreenDescriptorRegistry registry)
        {
            // The appearance screen (movie 'FaceGen'): the character-creation stage and
            // the map's V key share this ViewModel through the same BodyGeneratorView,
            // so this one registration serves both. The first list row is the CATEGORY
            // ROW (user design): "Body, 1 of 7" — Left/Right on it switch categories,
            // and Tab/Shift+Tab do the same from anywhere. The game's own Q and E turn
            // them too: a turned category is told by TabChangeProperty, whichever key it
            // was (round 147). Enter/Escape stay native (Done/Cancel on the map screen,
            // stage advance/back in character creation — both decompile-verified).
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.FaceGenerator.FaceGenVM",
                new ScreenDescriptor("Appearance")
                {
                    // The screen's title names it, in the game's words ("Character
                    // Customization"), as a game menu's does; "Appearance" is for the log.
                    AnnounceProperties = new[] { "Title" },
                    ScreenNameSpeech = ScreenNameSpeech.Never,
                    AttachHint = "The first row is the category; Left and Right on it, or Tab, "
                        + "switch categories. Up and down browse, Left and Right adjust values, "
                        + "styles, and colors, Space presses buttons and plays the voice. "
                        + "Enter confirms, Escape cancels.",
                    CustomListSource = CreateFaceGenSource,
                    SuppressEnterActivation = true,
                    TabNextMethod = "SelectNextTab",
                    TabPreviousMethod = "SelectPreviousTab",
                    TabAnnounce = ComposeFaceGenTab,
                    TabChangeProperty = "Tab",
                });
        }
    }
}
