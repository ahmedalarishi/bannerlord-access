using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The character sheet: hero selector, attributes, skills with perk choices, stats, and traits.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>The one state in which the game opens its perk chooser (PerkVM.PerkStates.EarnedButNotSelected, v1.5.7).</summary>
        private const int PerkReadyToChoose = 1;

        /// <summary>
        /// A perk's state in words, by the game's PerkVM.PerkStates (read from the game's
        /// code, v1.5.7): not earned, earned and ready, chosen, its other choice taken, and
        /// earned behind an earlier choice not made yet.
        /// </summary>
        private static string DescribePerkState(int state)
        {
            switch (state)
            {
                case 0: return Services.ShortWords.Locked();
                case PerkReadyToChoose: return Services.StateWords.PerkReadyToChoose();
                case 2: return Services.StateWords.PerkActive();
                case 3: return Services.StateWords.PerkNotChosen();
                case 4: return Services.StateWords.PerkEarlierPerkFirst();
                default: return string.Empty;
            }
        }

        /// <summary>
        /// The skill details' governing attribute row: "Governed by Vigor". The sighted
        /// panel shows the abbreviation ("VIG"); attributes are spoken by their full names
        /// (the user's round-44 ruling), with the game's abbreviation as the fallback when
        /// no name reads (round 89, from the field log: the row read just "VIG").
        /// </summary>
        internal static string? DescribeGoverningAttributes(IEnumerable<string> names, string? abbreviations)
        {
            var full = new List<string>();
            foreach (string name in names)
            {
                if (!string.IsNullOrWhiteSpace(name))
                {
                    full.Add(name.Trim());
                }
            }

            if (full.Count > 0)
            {
                return "Governed by " + string.Join(", ", full);
            }

            return string.IsNullOrWhiteSpace(abbreviations) ? null : "Governed by " + abbreviations!.Trim();
        }

        /// <summary>
        /// Why no focus point can go into a skill, as the game says it: the last line of the
        /// hint on the button that adds one, which shows while the button is grey too. Its
        /// lines are "Focus Points", the focus the skill has, and then the reason (SkillVM.
        /// RefreshCanAddFocus and CampaignUIHelper.GetAddFocusHintString, read from the game's
        /// code, v1.5.7). Null where the hint has no text.
        /// </summary>
        private static string? WhyNoFocus(object skill, Services.LogService log)
        {
            string? hint = ReflectionAccess.ReadPropertyAsText(skill, "AddFocusHint.HintText", log);
            string? reason = (hint ?? string.Empty).Split('\n').Select(line => line.Trim()).LastOrDefault(line => line.Length > 0);
            return string.IsNullOrEmpty(reason) ? null : reason;
        }

        /// <summary>
        /// The character sheet (movie 'CharacterDeveloper', C on the map). One list per
        /// hero (user design): the hero selector row first (Left/Right switch, and the
        /// game's own Q/E keys do the same), unspent-point rows, then Attributes,
        /// Skills, Party Role, and Traits sections. Right on a skill drills into
        /// its description, learning rate, effect lines, and perk rows; Left returns.
        /// Space spends: a focus point on a skill, an attribute point on an attribute
        /// (both through the VMs' own gated Execute methods; pending until the native
        /// Enter commits or Escape cancels) — and on a "ready to choose" perk
        /// it opens the game's own chooser (the ActivationPopup mechanic, IsActive
        /// probe). All reads live per call.
        /// </summary>
        internal static ListSource? CreateCharacterSheetSource(object viewModel, Services.LogService log)
        {
            object? drilledSkill = null;

            object? Hero() => ReflectionAccess.ReadProperty<object>(viewModel, "CurrentCharacter", log);

            List<object> ItemsOf(object? host, string property)
            {
                var items = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(host, property, log)
                    is System.Collections.IList list)
                {
                    foreach (object? item in list)
                    {
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                }

                return items;
            }

            string HeroRowText()
            {
                string name = ReflectionAccess.ReadProperty<string>(viewModel, "CurrentCharacterNameText", log)
                    ?? "Hero";
                object? selector = ReflectionAccess.ReadProperty<object>(viewModel, "CharacterList", log);
                int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", log);
                int count = ReflectionAccess.ReadProperty<object>(selector, "ItemList", log)
                    is System.Collections.IList heroes ? heroes.Count : 0;
                return count > 1 ? $"Hero: {name}, {index + 1} of {count}" : $"Hero: {name}";
            }

            string SkillName(object skill) => ReflectionAccess.ReadProperty<string>(skill, "NameText", log) ?? "Skill";

            string SkillRowText(object skill)
            {
                int level = ReflectionAccess.ReadProperty<int>(skill, "Level", log);
                int focus = ReflectionAccess.ReadProperty<int>(skill, "CurrentFocusLevel", log);
                var parts = new List<string> { $"{SkillName(skill)} {level}", $"focus {focus}" };
                int unopened = ReflectionAccess.ReadProperty<int>(skill, "NumOfUnopenedPerks", log);
                if (unopened > 0)
                {
                    parts.Add(unopened == 1 ? "1 perk to choose" : $"{unopened} perks to choose");
                }

                if (ReflectionAccess.ReadProperty<bool>(skill, "CanAddFocus", log))
                {
                    parts.Add("can add focus");
                }

                return string.Join(", ", parts);
            }

            string PerkName(object perk)
            {
                // The real localized name lives on the underlying PerkObject
                // (PropertyObject.Name, verified); the VM's PerkId is an internal
                // path-prefixed id ("SPPerks\..." — field round 43 heard the prefix),
                // kept only as the fallback with its path stripped.
                string? name = ReflectionAccess.ReadPropertyAsText(perk, "Perk.Name", log);
                if (string.IsNullOrWhiteSpace(name))
                {
                    string id = ReflectionAccess.ReadProperty<string>(perk, "PerkId", log) ?? "Perk";
                    int cut = id.LastIndexOfAny(new[] { '\\', '/' });
                    name = Services.CamelCase.Split(cut >= 0 ? id.Substring(cut + 1) : id);
                }

                return name!;
            }

            int PerkState(object perk) => ReflectionAccess.ReadProperty<int>(perk, "PerkState", log);

            string PerkRowText(object perk)
            {
                int level = ReflectionAccess.ReadProperty<int>(perk, "Level", log);
                string state = DescribePerkState(PerkState(perk));
                string text = $"{PerkName(perk)}, at {level}";
                if (state.Length > 0)
                {
                    text = $"{text}, {state}";
                }

                // Sighted players read the description on hover — it rides the row here.
                string? description = ReflectionAccess.ReadPropertyAsText(perk, "Perk.Description", log);
                return string.IsNullOrWhiteSpace(description) ? text : $"{text}. {description}";
            }

            // "Vigor: 4". The view model's Name is the abbreviation ("VIG") and its Description
            // a composite ending in the sighted panel's bound-skills intro line (both verified,
            // field round 44); the underlying AttributeType, a PropertyObject, carries the pure
            // full name and description.
            string AttributeWithValue(object attribute)
            {
                string? name = ReflectionAccess.ReadPropertyAsText(attribute, "AttributeType.Name", log);
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = ReflectionAccess.ReadProperty<string>(attribute, "Name", log) ?? "Attribute";
                }

                return $"{name}: {ReflectionAccess.ReadProperty<int>(attribute, "AttributeValue", log)}";
            }

            // Why Space does nothing on a row: the short name of the thing, and why, by the
            // owner's answers of round 155. For a skill whose focus cannot rise the game has a
            // reason (round 154). For a perk that cannot be chosen and an attribute with no point
            // to give it has none, so the state stands there, or the value. Null where Space does
            // something, and where a skill's reason cannot be read.
            string? WhySpaceDoesNothing(string kind, object item)
            {
                switch (kind)
                {
                    case "skill":
                    case "skillRow":
                        return !ReflectionAccess.ReadProperty<bool>(item, "CanAddFocus", log) && WhyNoFocus(item, log) is string reason
                            ? Services.Sentences.Join(new[] { SkillName(item), reason })
                            : null;
                    case "attribute":
                        return ReflectionAccess.ReadProperty<bool>(item, "CanAddPoint", log)
                            ? null
                            : AttributeWithValue(item);
                    case "perk":
                        return PerkState(item) == PerkReadyToChoose
                            ? null
                            : $"{PerkName(item)}, {DescribePerkState(PerkState(item))}";
                    default:
                        return null;
                }
            }

            // A part's title as the screen writes it; the mod's own word where the screen gives none.
            string Title(string property, string modsWord)
            {
                string? title = ReflectionAccess.ReadProperty<string>(viewModel, property, log);
                return string.IsNullOrWhiteSpace(title) ? modsWord : title!;
            }

            List<(string? FixedText, object? Item, string Kind)> Flatten()
            {
                var flat = new List<(string?, object?, string)>();
                object? hero = Hero();

                if (drilledSkill != null)
                {
                    flat.Add((null, drilledSkill, "skill"));
                    string? description = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "DescriptionText", log);
                    if (!string.IsNullOrWhiteSpace(description))
                    {
                        flat.Add((description, null, "info"));
                    }

                    // The panel shows the governing attribute's abbreviation ("VIG",
                    // SkillVM.AttributesText); attributes are spoken by their full names
                    // (the user's round-44 ruling), read from the skill's own attributes.
                    var attributeNames = new List<string>();
                    foreach (object attribute in ReflectionAccess.ReadList(drilledSkill, "Skill.Attributes", log))
                    {
                        attributeNames.Add(ReflectionAccess.ReadPropertyAsText(attribute, "Name", log) ?? string.Empty);
                    }

                    string? governedBy = DescribeGoverningAttributes(
                        attributeNames, ReflectionAccess.ReadProperty<string>(drilledSkill, "AttributesText", log));
                    if (governedBy != null)
                    {
                        flat.Add((governedBy, null, "info"));
                    }

                    string? rate = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "CurrentLearningRateText", log);
                    if (!string.IsNullOrWhiteSpace(rate))
                    {
                        flat.Add((rate, null, "info"));
                    }

                    // How the skill is actually raised — hover text sighted players get.
                    string? howToLearn = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "HowToLearnText", log);
                    if (!string.IsNullOrWhiteSpace(howToLearn))
                    {
                        string title = ReflectionAccess.ReadProperty<string>(
                            drilledSkill, "HowToLearnTitle", log) ?? "How to learn";
                        flat.Add((string.IsNullOrWhiteSpace(title)
                            ? howToLearn!
                            : $"{title}: {howToLearn}", null, "info"));
                    }

                    foreach (object effect in ItemsOf(drilledSkill, "SkillEffects"))
                    {
                        string? line = ReflectionAccess.ReadProperty<string>(effect, "Item", log);
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            flat.Add((line, null, "info"));
                        }
                    }

                    var perks = ItemsOf(drilledSkill, "Perks");
                    flat.Add((perks.Count == 0 ? "Perks, none" : "Perks", null, "heading"));
                    foreach (object perk in perks)
                    {
                        flat.Add((null, perk, "perk"));
                    }

                    return flat;
                }

                flat.Add((null, null, "heroRow"));

                // The level the screen shows beside the hero's name: the game's level icon,
                // named by its own hint, with the hero's level; then the level bar's text.
                // HeroNextLevelText holds the next level and is hidden on the screen
                // (CharacterDeveloper.xml, read from the game, v1.5.7).
                string? level = ReflectionAccess.ReadProperty<string>(hero, "CurrentCharacterLevelLbl", log);
                string? progress = ReflectionAccess.ReadProperty<string>(hero, "LevelProgressText", log);
                if (!string.IsNullOrWhiteSpace(level))
                {
                    string levelText = Services.LabelValue.Join(
                        ReflectionAccess.ReadPropertyAsText(viewModel, "LevelHint.HintText", log), level);
                    flat.Add((string.IsNullOrWhiteSpace(progress)
                        ? levelText
                        : $"{levelText}, {progress!.Trim()}", null, "info"));
                }

                string focusLabel = ReflectionAccess.ReadProperty<string>(hero, "FocusPointsText", log)
                    ?? string.Empty;
                if (string.IsNullOrWhiteSpace(focusLabel))
                {
                    focusLabel = "Focus points";
                }

                flat.Add((
                    $"{focusLabel}: {ReflectionAccess.ReadProperty<int>(hero, "UnspentCharacterPoints", log)}",
                    null, "info"));
                flat.Add((
                    $"Attribute points: {ReflectionAccess.ReadProperty<int>(hero, "UnspentAttributePoints", log)}",
                    null, "info"));

                flat.Add(("Attributes", null, "heading"));
                foreach (object attribute in ItemsOf(hero, "Attributes"))
                {
                    flat.Add((null, attribute, "attribute"));
                }

                flat.Add((Title("SkillsText", "Skills"), null, "heading"));
                foreach (object skill in ItemsOf(hero, "Skills"))
                {
                    flat.Add((null, skill, "skillRow"));
                }

                // Over the fief the hero governs and their role in the party (round 158).
                flat.Add((Title("PartyRoleText", "Character"), null, "heading"));
                foreach (object stat in ItemsOf(hero, "CharacterStats"))
                {
                    string definition = ReflectionAccess.ReadProperty<string>(stat, "Definition", log)
                        ?? string.Empty;
                    string value = ReflectionAccess.ReadProperty<string>(stat, "Value", log) ?? string.Empty;
                    // v1.5.7 puts whole texts in the definition with an empty value
                    // ("Surgeon", "Governor of Furbec"); round 89 read "Surgeon: ".
                    flat.Add((Services.LabelValue.Join(definition, value), null, "info"));
                }

                var traits = ItemsOf(hero, "Traits");
                flat.Add((traits.Count == 0 ? "Traits, none" : "Traits", null, "heading"));
                foreach (object trait in traits)
                {
                    string? row = DescribeTrait(trait, log);
                    if (row != null)
                    {
                        flat.Add((row, null, "info"));
                    }
                }

                return flat;
            }

            string TextFor((string? FixedText, object? Item, string Kind) entry)
            {
                if (entry.FixedText != null)
                {
                    return entry.FixedText;
                }

                switch (entry.Kind)
                {
                    case "heroRow":
                        return HeroRowText();
                    case "attribute":
                    {
                        string text = AttributeWithValue(entry.Item!);
                        if (ReflectionAccess.ReadProperty<bool>(entry.Item, "CanAddPoint", log))
                        {
                            text += ", can increase";
                        }

                        // The governed skills, as the sighted inspect panel shows them.
                        var governed = new List<string>();
                        foreach (object bound in ItemsOf(entry.Item, "BoundSkills"))
                        {
                            string? skillName = ReflectionAccess.ReadProperty<string>(bound, "Name", log);
                            if (!string.IsNullOrWhiteSpace(skillName))
                            {
                                governed.Add(skillName!);
                            }
                        }

                        if (governed.Count > 0)
                        {
                            text += $", governs {string.Join(", ", governed)}";
                        }

                        // The inspect panel's attribute description, for parity — read
                        // pure from the AttributeType, not the VM's composite.
                        string? description = ReflectionAccess.ReadPropertyAsText(
                            entry.Item, "AttributeType.Description", log);
                        return string.IsNullOrWhiteSpace(description) ? text : $"{text}. {description}";
                    }

                    case "skillRow":
                    case "skill":
                        return entry.Item == null ? "Skill" : SkillRowText(entry.Item);
                    case "perk":
                        return entry.Item == null ? "Perk" : PerkRowText(entry.Item);
                    default:
                        return "Entry";
                }
            }

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : Services.FallbackNames.UnnamedItem();
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                // Round 95: the section rows are headings, and a skill opens its details
                // and perks on Right.
                marksAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return RowMarks.None;
                    }

                    switch (flat[index].Kind)
                    {
                        case "heading":
                            return RowMarks.Heading;
                        case "skillRow":
                            return RowMarks.Submenu;
                        default:
                            return RowMarks.None;
                    }
                },
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    // What takes nothing has answered already: its refusal below.
                    (_, object? item, string kind) = flat[index];
                    switch (kind)
                    {
                        case "attribute":
                            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAddAttributePoint", log);
                            break;
                        case "skillRow":
                        case "skill":
                            if (ReflectionAccess.ReadProperty<bool>(item, "CanAddFocus", log))
                            {
                                ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAddFocus", log);
                            }
                            else
                            {
                                log.Debug("Focus point not addable here.");
                            }

                            break;
                        case "perk":
                            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteStartSelection", log);
                            break;
                    }
                },
                activationRefusalAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return null;
                    }

                    (_, object? item, string kind) = flat[index];
                    string? why = item == null ? null : WhySpaceDoesNothing(kind, item);
                    return why == null ? null : Services.Sentences.Finish(why);
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Item : null;
                },
                adjustAt: (index, direction) =>
                {
                    var flat = Flatten();

                    if (drilledSkill != null)
                    {
                        if (direction < 0)
                        {
                            drilledSkill = null;
                            return "Skills.";
                        }

                        return null;
                    }

                    if (index < 0 || index >= flat.Count)
                    {
                        return null;
                    }

                    (_, object? item, string kind) = flat[index];
                    if (kind == "heroRow")
                    {
                        object? selector = ReflectionAccess.ReadProperty<object>(viewModel, "CharacterList", log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector,
                            direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem",
                            log);
                        return HeroRowText();
                    }

                    if (direction > 0 && kind == "skillRow" && item != null)
                    {
                        drilledSkill = item;
                        int perkCount = ItemsOf(item, "Perks").Count;
                        string noun = perkCount == 1 ? "perk" : "perks";
                        return $"{SkillName(item)}. {perkCount} {noun}. Left goes back.";
                    }

                    return null;
                });
        }

        /// <summary>
        /// One trait row (EncyclopediaTraitItemVM, shared by the character sheet, the clan
        /// member panel and the encyclopedia): "Mercy 1", then the trait's hover tooltip —
        /// v1.5.7 made it a delegate-based tooltip (the level's name, the description,
        /// then each effect with its bonus — CampaignUIHelper.GetTraitEffectTooltip), read
        /// through the game's own delegate like every other tooltip. Null without an id.
        /// </summary>
        internal static string? DescribeTrait(object trait, Services.LogService log)
        {
            string? id = ReflectionAccess.ReadProperty<string>(trait, "TraitId", log);
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            int value = ReflectionAccess.ReadProperty<int>(trait, "Value", log);
            string row = $"{Services.CamelCase.Split(id!)} {value}";
            string? tooltip = TooltipReader.ReadBasicTooltip(
                ReflectionAccess.ReadProperty<object>(trait, "Hint", log), log);
            return string.IsNullOrWhiteSpace(tooltip) ? row : $"{row}. {tooltip}";
        }

        /// <summary>
        /// The perk chooser (PerkSelectionVM, embedded — signals with IsActive): the
        /// candidates carry full name, role, and description; Space picks one and the
        /// game closes the chooser itself.
        /// </summary>
        private static readonly ScreenDescriptor CharacterPerkSelection = new ScreenDescriptor("Perk choice")
        {
            AttachHint = "Up and down browse the perks, Space picks one.",
            ListPropertyName = "AvailablePerks",
            ItemTextProperty = "PerkName",
            ItemTextExtraParts = new[]
            {
                (string.Empty, "PerkRole", false),
                (string.Empty, "PerkDescription", false),
            },
            ItemActivateMethod = "ExecuteSelection",
            SuppressEnterActivation = true,
        };

        /// <summary>The character sheet: hero selector, attributes, skills with perk choices, stats, and traits.</summary>
        private static void RegisterCharacterSheet(ScreenDescriptorRegistry registry)
        {
            // The character sheet (movie 'CharacterDeveloper', C on the map): hero
            // selector row + points + Attributes/Skills/Party Role/Traits sections;
            // Right drills into a skill (description, learning rate, effects, perks),
            // Space spends points and opens perk choices. Native keys
            // (GauntletCharacterDeveloperScreen, read from the game's code, v1.5.7):
            // Enter = Done (commits pending points), Escape = cancel, Q/E = the
            // game's own hero switching (re-announced via the CurrentCharacter change
            // event). The game's Reset is a gamepad button only, so the keys leave it out.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.CharacterDeveloperVM",
                new ScreenDescriptor("Character sheet")
                {
                    AnnounceProperties = new[] { "CurrentCharacterNameText" },
                    ReannounceOnPropertyChange = new[] { "CurrentCharacter" },
                    AttachHint = "Up and down browse. Space spends a point on the focused skill or "
                        + "attribute, and picks a perk that is ready to choose. Right opens a "
                        + "skill's details and perks, Left goes back. Left and Right on the hero "
                        + "row switch heroes; Q and E do too. Enter saves and closes, Escape cancels.",
                    CustomListSource = CreateCharacterSheetSource,
                    AdjustRebuildsList = true,
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    ActivationPopupProperty = "CurrentCharacter.PerkSelection",
                    ActivationPopupVisibleProperty = "IsActive",
                    ActivationPopupDescriptor = CharacterPerkSelection,
                });
        }
    }
}
