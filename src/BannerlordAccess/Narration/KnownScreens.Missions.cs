using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Mission surfaces: battle deployment, the tournament lobby, board games, the scoreboard, battle orders, and name markers.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The panel of the arena's practice fight (movie 'ArenaPracticeFight'; the view model
        /// and its prefab read from the game, v1.5.7). Three lines in the game's words, at the
        /// top left while the player fights: the opponents the player has beaten, the opponents
        /// remaining, and what was earned. None while the panel is hidden: the game goes on
        /// setting the lines then, and they count the arena's show fights. What was earned is
        /// not said at its changes (the owner's choice, round 129): the arena master says it
        /// when the round is over, in the game's words.
        /// </summary>
        private static IReadOnlyList<PanelLine>? PracticePanelLines(object viewModel, LogService log) =>
            !ReflectionAccess.ReadProperty<bool>(viewModel, "IsPlayerPracticing", log)
                ? null
                : new[]
                {
                    new PanelLine(ReflectionAccess.ReadProperty<string>(viewModel, "OpponentsBeatenText", log)),
                    new PanelLine(ReflectionAccess.ReadProperty<string>(viewModel, "OpponentsRemainingText", log)),
                    new PanelLine(ReflectionAccess.ReadProperty<string>(viewModel, "PrizeText", log), onlyWithTheWhole: true),
                };

        /// <summary>
        /// The objective at the top left of a raid on a hideout and of a prison break (movie
        /// 'MissionObjectives'; the view model and its prefab read from the game, v1.5.7): its
        /// title, its text, and where it is counted how far it is, which the screen shows as a
        /// bar and "3/12". None while there is no objective: the game leaves the words of the
        /// last one where they are.
        /// </summary>
        private static IReadOnlyList<PanelLine>? MissionObjectiveLines(object viewModel, LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsEnabled", log))
            {
                return null;
            }

            int Number(string property) => ReflectionAccess.ReadProperty<int>(viewModel, property, log);
            return new[]
            {
                Objective(ReflectionAccess.ReadProperty<string>(viewModel, "Title", log)),
                new PanelLine(ReflectionAccess.ReadProperty<string>(viewModel, "Description", log)),
                new PanelLine(ReflectionAccess.ReadProperty<bool>(viewModel, "HasProgress", log)
                    ? $"{Number("CurrentProgress")} of {Number("RequiredProgress")}"
                    : null),
            };
        }

        /// <summary>
        /// The warning at the edge of a scene's area (movie 'BoundaryCrossing'; the view model, its
        /// prefab and the handler behind it read from the game, v1.5.7): the game's words, the
        /// seconds it still waits, and the way back. None while the player is inside: the game
        /// leaves the words and the seconds of the last time where they are.
        /// </summary>
        private static IReadOnlyList<PanelLine>? AreaEdgeLines(object viewModel, LogService log, Func<AreaEdge?>? readAreaEdge) =>
            !ReflectionAccess.ReadProperty<bool>(viewModel, "Show", log)
                ? null
                : new[]
                {
                    new PanelLine(ReflectionAccess.ReadProperty<string>(viewModel, "WarningText", log)),
                    AreaEdgeWords.Countdown(ReflectionAccess.ReadProperty<int>(viewModel, "Countdown", log)),
                    new PanelLine(AreaEdgeWords.WayBack(EdgeNow(readAreaEdge, log)), onlyWithTheWhole: true),
                };

        /// <summary>The game takes the window away when the player is back, and also when they fall outside or the scene ends.</summary>
        private static string? AreaEdgeGone(LogService log, Func<AreaEdge?>? readAreaEdge) =>
            EdgeNow(readAreaEdge, log)?.IsInside == true ? AreaEdgeWords.BackInside : null;

        private static AreaEdge? EdgeNow(Func<AreaEdge?>? readAreaEdge, LogService log) =>
            ReflectionAccess.Guard<AreaEdge?>(log, "edge of the area", null, () => readAreaEdge?.Invoke());

        /// <summary>The line of a panel that says what to do, with the word for what it is.</summary>
        private static PanelLine Objective(string? text) => new PanelLine(string.IsNullOrEmpty(text) ? null : "Objective. " + text);

        /// <summary>
        /// The battle scoreboard: the numbers of both sides while the game shows the board, and
        /// the battle's end with its result, whether the board is up or not. What the battle
        /// earned is read with the board, where the screen has it. Enter leaves the battle only
        /// while the board is up (MissionGauntletBattleScore, v1.5.7): without it, Enter opens the
        /// game's event log, so the end names the key that brings the board.
        /// </summary>
        private static string? ComposeScoreboard(object viewModel, Services.LogService log)
        {
            bool isOver = ReflectionAccess.ReadProperty<bool>(viewModel, "IsOver", log);
            bool shown = ReflectionAccess.ReadProperty<bool>(viewModel, "ShowScoreboard", log);
            if (!isOver && !shown)
            {
                return null;
            }

            var parts = new List<string>();
            void Add(string? text)
            {
                if (!string.IsNullOrWhiteSpace(text))
                {
                    parts.Add(text!);
                }
            }

            if (isOver)
            {
                Add("Battle over.");
                Add(ReflectionAccess.ReadProperty<string>(viewModel, "BattleResult", log));
                if (shown)
                {
                    foreach (object earned in ReflectionAccess.ReadList(viewModel, "BattleResults", log))
                    {
                        Add(ReflectionAccess.ReadProperty<string>(earned, "Text", log));
                    }
                }
            }

            AppendScoreboardSide(parts, viewModel, "Defenders", log);
            AppendScoreboardSide(parts, viewModel, "Attackers", log);
            if (isOver)
            {
                Add(shown ? "Press Enter to continue." : "Press Tab for the results, then Enter to continue.");
            }

            return parts.Count == 0 ? null : Sentences.Join(parts);
        }

        private static void AppendScoreboardSide(
            List<string> parts, object viewModel, string sideProperty, Services.LogService log)
        {
            object? side = ReflectionAccess.ReadProperty<object>(viewModel, sideProperty, log);
            if (side == null)
            {
                return;
            }

            object? score = ReflectionAccess.ReadProperty<object>(side, "Score", log);
            if (score == null)
            {
                return;
            }

            string label = ReflectionAccess.ReadProperty<bool>(side, "IsPlayerSide", log)
                ? "Your side"
                : "Enemy side";
            int remaining = ReflectionAccess.ReadProperty<int>(score, "Remaining", log);
            int dead = ReflectionAccess.ReadProperty<int>(score, "Dead", log);
            int wounded = ReflectionAccess.ReadProperty<int>(score, "Wounded", log);
            parts.Add($"{label}: {remaining} remaining, {dead} dead, {wounded} wounded.");
        }

        /// <summary>
        /// The battle order panel as a whole: the formations' cards, then the order sets with
        /// their keys. Opening a set and executing orders announce through the order system's own
        /// static events (see the mission behavior), not through this composer. Without troops
        /// the panel is no news, and only <paramref name="askedFor"/> is it read.
        /// </summary>
        private static string? ComposeOrderSets(object viewModel, LogService log, Func<OrderPanel?>? readOrderPanel, KeyBindings keys, bool askedFor)
        {
            // In a mission the order panel's own reader answers: the formation cards read
            // live, then the sets with their real keys (round 111). Without it (no
            // mission behavior of the mod's, or a failed read) the sets alone are read.
            // The reader is handed over at registration (round 132).
            OrderPanel? panel = ReflectionAccess.Guard<OrderPanel?>(log, "order panel overview", null, () => readOrderPanel?.Invoke());
            if (panel != null)
            {
                return panel.Cards.Count > 0 || askedFor ? OrderPanelWords.Overview(panel.Cards, panel.Sets, keys) : null;
            }

            if (!(ReflectionAccess.ReadProperty<object>(viewModel, "OrderSets", log)
                is System.Collections.IList sets) || sets.Count == 0)
            {
                return null;
            }

            var named = new List<(string Key, string Name)>();
            for (int i = 0; i < sets.Count; i++)
            {
                object? set = sets[i];
                if (set == null)
                {
                    continue;
                }

                string? name = ReflectionAccess.ReadProperty<string>(set, "Name", log);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    named.Add((OrderPanelWords.KeyNow(keys.Game, null, i), name!));
                }
            }

            return named.Count == 0
                ? null
                : $"Battle orders. {OrderPanelWords.Sets(named)}. {KeySentence.Say(keys, OrderSetsKeys)}";
        }

        /// <summary>The keys said after the order sets alone, where the mod has no hand in the scene: as written while the game binds each as it starts (round 156).</summary>
        private static readonly KeySentence[] OrderSetsKeys =
        {
            KeySentence.OfTheGames("F9 goes back.", "{0} goes back.", GameKeyId.Orders[OrderPanelWords.ReturnIndex]),
            KeySentence.OfTheGames("Digits select formations.", "Each formation's key selects it.", GameKeyId.Hearers),
        };

        internal const string OrderTransferHint =
            "Left and Right change how many troops go; with Shift ten at a time, with Ctrl all or one. "
            + "Down to a formation and Space sends them there. Enter confirms, Escape cancels.";

        /// <summary>What the popup's button waits for. The game gives no reason for it, on the screen or in a tooltip (OrderTransferPopup.xml, v1.5.7).</summary>
        private const string NoTransferTarget = "Choose a formation to send them to first";

        /// <summary>
        /// The troop transfer popup of the battle order panel (round 111; movie 'OrderBar',
        /// MissionOrderTroopControllerVM, decompiled and prefab-checked v1.5.7). The game
        /// opens it with every other formation as a possible target and all the selected
        /// formations' troops as the amount. Its Confirm and Exit keys are the game's own
        /// while it is open (GauntletOrderUIHandler); the slider and the target were for
        /// the mouse alone. Rows: the amount, each formation, and the popup's two buttons
        /// under the game's own labels.
        /// </summary>
        internal static ListSource? CreateOrderTransferSource(object viewModel, Services.LogService log)
        {
            object? Controller() => ReflectionAccess.ReadProperty<object>(viewModel, "TroopController", log);

            int Value() => ReflectionAccess.ReadProperty<int>(Controller(), "TransferValue", log);
            int Max() => ReflectionAccess.ReadProperty<int>(Controller(), "TransferMaxValue", log);
            string Amount() => $"Amount: {Value()} of {Max()}";

            string? AdjustAmount(int direction)
            {
                // The screen keys hand over a step of one, a hundred with Shift and a thousand
                // with Ctrl (the barter screen's gold); here: one, ten, and all the way.
                int size = Math.Abs(direction);
                int step = size >= 1000 ? Max() : size >= 100 ? 10 : 1;
                int wanted = Value() + (direction > 0 ? step : -step);
                int clamped = Math.Max(1, Math.Min(Max(), wanted));
                ReflectionAccess.WriteProperty(Controller(), "TransferValue", clamped, log);
                return Amount();
            }

            // The numbers that the formation's card in the popup prints: one for each kind, with
            // the player among them. The game lists a kind only while it has troops
            // (OrderTroopItemVM.SetFormationClassFromFormation, v1.5.7). CurrentMemberCount
            // leaves the player out and is on no screen.
            string Contents(object target)
            {
                var kinds = new List<string>();
                foreach (object kind in ReflectionAccess.ReadList(target, "ActiveFormationClasses", log))
                {
                    string? word = Services.OrderPanelWords.KindWord(ReflectionAccess.ReadProperty<int>(kind, "FormationClassValue", log));
                    int count = ReflectionAccess.ReadProperty<int>(kind, "TroopCount", log);
                    kinds.Add(word == null ? Services.OrderPanelWords.Troops(count) : $"{word} {count}");
                }

                return kinds.Count > 0 ? string.Join(", ", kinds) : "empty";
            }

            string Number(object target) => ReflectionAccess.ReadProperty<string>(target, "FormationName", log) ?? string.Empty;

            List<PanelRow> Rows()
            {
                var rows = new List<PanelRow>
                {
                    new PanelRow(Amount, adjust: AdjustAmount, refusal: () => ListNavigator.ArrowsChangeIt, marks: RowMarks.Scale),
                };
                foreach (object each in ReflectionAccess.ReadList(Controller(), "TransferTargetList", log))
                {
                    object target = each;
                    rows.Add(new PanelRow(
                        () => $"To formation {Number(target)}: {Contents(target)}"
                            + (ReflectionAccess.ReadProperty<bool>(target, "IsSelected", log) ? ", " + RowWords.Selected() : string.Empty),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(target, "IsSelectable", log),
                        disabledReason: () => "the troops come from it",
                        activateForResult: () =>
                        {
                            ReflectionAccess.InvokeMethodWithArgs(Controller(), "ExecuteSelectTransferTroop", new[] { target }, log);
                            return ReflectionAccess.ReadProperty<string>(Controller(), "TransferTitleText", log);
                        }));
                }

                rows.Add(new PanelRow(
                    () => ReflectionAccess.ReadProperty<string>(Controller(), "AcceptText", log) ?? "Accept",
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(Controller(), "IsTransferValid", log),
                    disabledReason: () => NoTransferTarget,
                    activateForResult: () =>
                    {
                        // What is about to happen, read before the popup closes and empties itself.
                        int amount = Value();
                        string to = string.Empty;
                        foreach (object target in ReflectionAccess.ReadList(Controller(), "TransferTargetList", log))
                        {
                            if (ReflectionAccess.ReadProperty<bool>(target, "IsSelected", log))
                            {
                                to = Number(target);
                            }
                        }

                        ReflectionAccess.TryInvokeParameterlessMethod(Controller(), "ExecuteConfirmTransfer", log);
                        return $"{amount} sent to formation {to}.";
                    }));
                rows.Add(new PanelRow(
                    () => ReflectionAccess.ReadProperty<string>(Controller(), "CancelText", log) ?? "Cancel",
                    activateForResult: () =>
                    {
                        ReflectionAccess.TryInvokeParameterlessMethod(Controller(), "ExecuteCancelTransfer", log);
                        return "Transfer canceled.";
                    }));
                return rows;
            }

            return PanelRow.ToSource(Rows);
        }

        /// <summary>The screen name of the battle order panel's overlay.</summary>
        public const string OrdersOverlayName = "Orders";

        /// <summary>Companion name of the mission name-marker host (quest markers in scenes).</summary>
        public const string NameMarkerCompanion = "NameMarker";

        /// <summary>
        /// The tournament lobby (movie 'Tournament', a layer on the arena mission):
        /// prize, current round, the fighters by team, the bet row, and the game's own
        /// action buttons. While a match runs the game hides this layer — the context
        /// goes unavailable and the normal combat keys take over; it returns when the
        /// round ends. All members verified v1.4.8.
        /// </summary>
        internal static ListSource? CreateTournamentSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                if (Text(viewModel, "PrizeItemName").Length > 0)
                {
                    rows.Add(new PanelRow(text: () => $"Prize: {Text(viewModel, "PrizeItemName")}"));
                }

                rows.Add(new PanelRow(text: () =>
                    $"Round {ReflectionAccess.ReadProperty<int>(viewModel, "ActiveRoundIndex", log) + 1} of 4"));

                object? match = ReflectionAccess.ReadProperty<object>(viewModel, "CurrentMatch", log);
                for (int team = 1; team <= 4 && match != null; team++)
                {
                    if (!(ReflectionAccess.ReadProperty<object>(match, $"Team{team}", log) is object teamVm)
                        || !ReflectionAccess.ReadProperty<bool>(teamVm, "IsValid", log))
                    {
                        continue;
                    }

                    bool first = true;
                    foreach (object fighter in ReflectionAccess.ReadList(teamVm, "Participants", log))
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(fighter, "IsValid", log))
                        {
                            continue;
                        }

                        string prefix = first ? $"Team {team}: " : string.Empty;

                        // A team's first fighter names the team: a stop for the heading key.
                        RowMarks marks = first ? RowMarks.SectionStart : RowMarks.None;
                        first = false;
                        rows.Add(new PanelRow(text: () =>
                        {
                            string line = prefix + Text(fighter, "Name");
                            if (ReflectionAccess.ReadProperty<bool>(fighter, "IsMainHero", log))
                            {
                                line += ", " + ShortWords.You();
                            }

                            string score = Text(fighter, "Score");
                            if (score.Length > 0)
                            {
                                line += $", score {score}";
                            }

                            return line;
                        },
                        marks: marks));
                    }
                }

                int maxBet = ReflectionAccess.ReadProperty<int>(viewModel, "MaximumBetValue", log);
                if (maxBet > 0)
                {
                    rows.Add(new PanelRow(
                        text: () => "Bet: "
                            + $"{ReflectionAccess.ReadProperty<int>(viewModel, "WageredDenars", log)} of "
                            + $"{ReflectionAccess.ReadProperty<int>(viewModel, "MaximumBetValue", log)} denars, "
                            + $"odds {Text(viewModel, "BetOddsText")}, possible winnings "
                            + $"{ReflectionAccess.ReadProperty<int>(viewModel, "ExpectedBetDenars", log)}",
                        adjust: direction =>
                        {
                            int max = ReflectionAccess.ReadProperty<int>(viewModel, "MaximumBetValue", log);
                            int current = ReflectionAccess.ReadProperty<int>(viewModel, "WageredDenars", log);
                            int target = Math.Max(0, Math.Min(max, current + direction * 10));
                            ReflectionAccess.WriteProperty(viewModel, "WageredDenars", target, log);
                            return $"{target} denars.";
                        },
                        activate: () =>
                        {
                            if (ReflectionAccess.ReadProperty<int>(viewModel, "WageredDenars", log) > 0)
                            {
                                ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteBet", log);
                            }
                        },
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "IsBetButtonEnabled", log),
                        marks: RowMarks.Scale));
                }

                void ActionRow(string labelProperty, string method, Func<bool>? disabled = null)
                {
                    rows.Add(new PanelRow(
                        text: () => Text(viewModel, labelProperty),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log),
                        disabled: disabled));
                }

                ActionRow("JoinTournamentText", "ExecuteJoinTournament",
                    () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanPlayerJoin", log));
                ActionRow("WatchRoundText", "ExecuteWatchRound",
                    () => ReflectionAccess.ReadProperty<bool>(viewModel, "CanPlayerJoin", log));
                ActionRow("SkipRoundText", "ExecuteSkipRound",
                    () => !ReflectionAccess.ReadProperty<bool>(viewModel, "IsTournamentIncomplete", log));
                rows.Add(new PanelRow(
                    text: () => "Skip until you fight",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, "ExecuteSkipAllRounds", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "IsTournamentIncomplete", log)));
                ActionRow("LeaveText", "ExecuteLeave");
                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>
        /// The Order of Battle (pre-battle deployment, movie 'OrderOfBattle'): every
        /// formation slot with its troop class, count, captain, and hero troops, class
        /// percentage sub-rows, the pool of heroes to assign, and the two actions.
        /// Space on a hero toggles its selection (the item's own ExecuteSelection);
        /// Space on a formation makes the single selected hero its captain through the
        /// game's ExecuteAcceptCaptain (exactly one selected, decompile-verified — this
        /// is also how a non-general player picks their own formation); U adds the
        /// selected heroes as hero troops, or removes a captain. Left/Right on a
        /// formation cycle its class through the game's selector; on a class sub-row
        /// they move the percentage (the Weight setter runs the game's redistribution).
        /// Begin/auto-deploy are rows because the view's Confirm and AutoDeploy hotkeys
        /// are gamepad-only (AreHotkeysEnabled requires Input.IsGamepadActive).
        /// All members verified v1.4.8.
        /// </summary>
        internal static ListSource? CreateOrderOfBattleSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            string HeroName(object? hero) =>
                ReflectionAccess.ReadPropertyAsText(hero, "Agent.Name", log) ?? "unknown hero";

            int SelectedCount() => ReflectionAccess.ReadProperty<int>(viewModel, "SelectedHeroCount", log);

            string ClassName(object formation)
            {
                string? localized = ReflectionAccess.ReadPropertyAsText(
                    formation, "FormationClassSelector.SelectedItem.Hint.HintText", log);
                if (!string.IsNullOrWhiteSpace(localized))
                {
                    return localized!;
                }

                string? raw = ReflectionAccess.ReadProperty<string>(
                    formation, "FormationClassSelector.SelectedItem.StringItem", log);
                return string.IsNullOrWhiteSpace(raw) ? "no troop type" : Services.CamelCase.Split(raw!);
            }

            string FormationText(object formation)
            {
                string title = Text(formation, "TitleText");
                if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                {
                    return $"Formation {title}: not in use";
                }

                int troops = ReflectionAccess.ReadProperty<int>(formation, "TroopCount", log);
                string captain = ReflectionAccess.ReadProperty<bool>(formation, "HasCaptain", log)
                    ? HeroName(ReflectionAccess.ReadProperty<object>(formation, "Captain", log))
                    : "none";
                string text = $"Formation {title}: {ClassName(formation)}, {Services.OrderPanelWords.Troops(troops)}, captain {captain}";
                int heroTroops = ReflectionAccess.ReadList(formation, "HeroTroops", log).Count;
                if (heroTroops > 0)
                {
                    text += heroTroops == 1 ? ", 1 hero troop" : $", {heroTroops} hero troops";
                }

                return text;
            }

            string? FormationAlternate(object formation)
            {
                if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                {
                    return "This formation is not in use.";
                }

                int selected = SelectedCount();
                if (selected >= 1)
                {
                    ReflectionAccess.InvokeParameterlessMethod(formation, "ExecuteAcceptHeroTroops", log);
                    return selected == 1 ? "Added one hero troop." : $"Added {selected} hero troops.";
                }

                if (ReflectionAccess.ReadProperty<bool>(formation, "HasCaptain", log))
                {
                    // Select the captain (the item's own selection; for a general the
                    // game clears others and selects the leader) then return the
                    // selection to the pool — the game's own unassignment path.
                    object? captain = ReflectionAccess.ReadProperty<object>(formation, "Captain", log);
                    string name = HeroName(captain);
                    ReflectionAccess.InvokeParameterlessMethod(captain, "ExecuteSelection", log);
                    ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteAcceptHeroes", log);
                    return $"{name} no longer leads formation {Text(formation, "TitleText")}.";
                }

                return "Select heroes below first: Ctrl plus Space adds them as hero troops, Space makes one the captain.";
            }

            bool General() => ReflectionAccess.ReadProperty<bool>(viewModel, "IsPlayerGeneral", log);

            // Round 70 (user design): every control carries a short live hint saying
            // what it does, computed from the current selection — read on focus, never
            // cached.
            string FormationHint(object formation)
            {
                int selected = SelectedCount();
                if (!General())
                {
                    return selected == 1
                        ? "Space places you in this formation"
                        : "Select yourself below, then Space here places you in this formation";
                }

                if (selected == 1)
                {
                    string hero = HeroName(ReflectionAccess.ReadProperty<object>(viewModel, "LastSelectedHeroItem", log));
                    return $"Space makes {hero} its captain; Ctrl plus Space adds them as a hero troop";
                }

                if (selected > 1)
                {
                    return $"Ctrl plus Space adds the {selected} selected heroes as hero troops";
                }

                return ReflectionAccess.ReadProperty<bool>(formation, "HasCaptain", log)
                    ? "Left and Right pick its troop types. Ctrl plus Space removes its captain"
                    : "Left and Right pick its troop types. Select a hero below, then Space here makes them its captain";
            }

            PanelRow FormationRow(object formation)
            {
                return new PanelRow(
                    text: () =>
                    {
                        string text = FormationText(formation);
                        return ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log)
                            ? $"{text}. {FormationHint(formation)}"
                            : text;
                    },
                    activate: () =>
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                        {
                            return;
                        }

                        // ExecuteAcceptCaptain silently clears the selection unless
                        // exactly one hero is selected — say why beforehand.
                        int selected = SelectedCount();
                        if (selected != 1)
                        {
                            log.Debug($"Captain assignment skipped: {selected} heroes selected.");
                            return;
                        }

                        ReflectionAccess.InvokeParameterlessMethod(formation, "ExecuteAcceptCaptain", log);
                    },
                    adjust: direction =>
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(formation, "IsAdjustable", log))
                        {
                            return ReflectionAccess.ReadPropertyAsText(formation, "CantAdjustHint.HintText", log)
                                ?? "This formation's type cannot be changed.";
                        }

                        object? selector = ReflectionAccess.ReadProperty<object>(
                            formation, "FormationClassSelector", log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                        return $"Formation {Text(formation, "TitleText")}: {ClassName(formation)}";
                    },
                    alternate: () => FormationAlternate(formation),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log),
                    item: () => formation,
                    identity: formation);
            }

            // A class-share row mirrors the game's model (OrderOfBattleVM, v1.4.8): a
            // share is adjustable only while ANOTHER formation also holds the same
            // troop type (CanAdjustWeight = matching classes > 1, and only for the
            // general); the lock (its hover hint: "Lock troop percentage from relative
            // changes.") merely shields a share from the rebalancing that follows a
            // change elsewhere. Field round 70: blaming the lock first sent the player
            // unlocking a share that could never move.
            PanelRow ClassRow(object classVm)
            {
                string Name() => Services.CamelCase.Split(ReflectionAccess.ReadProperty<object>(classVm, "Class", log)
                    ?.ToString() ?? "Troops");

                bool Locked() => ReflectionAccess.ReadProperty<bool>(classVm, "IsLocked", log);

                bool Adjustable() => ReflectionAccess.ReadProperty<bool>(classVm, "IsAdjustable", log);

                // Why the share cannot move, true whatever the count says: a formation set to a kind
                // can hold troops of another. In a siege one set to Ranged held 119, none of them
                // ranged, and the row read "0 of 0 troops" (round 158).
                bool NobodyIsOne() => Services.SpokenCount.IsOutOfNone(Text(classVm, "TroopCountText"));

                string WhyFixed(string type) => NobodyIsOne()
                    ? $"You have no {type} troops in this battle"
                    : $"Only this formation is set to {type}";

                string State()
                {
                    int weight = ReflectionAccess.ReadProperty<int>(classVm, "Weight", log);
                    string count = Text(classVm, "TroopCountText");
                    string text = $"{Name()}: {weight} percent";
                    if (count.Length > 0)
                    {
                        text += $", {Services.SpokenCount.Speak(count)} troops";
                    }

                    if (Locked())
                    {
                        text += ", " + ShortWords.Locked();
                    }

                    return text;
                }

                string Hint()
                {
                    string type = Name().ToLowerInvariant();
                    if (!General())
                    {
                        return "Only the general can change shares";
                    }

                    if (!Adjustable())
                    {
                        return NobodyIsOne()
                            ? WhyFixed(type)
                            : $"{WhyFixed(type)}. Give another formation {type} with Left and Right on its row to split them";
                    }

                    return Locked()
                        ? "It keeps its value while other shares move. Space unlocks it"
                        : $"Left and Right move this share of your {type} by five. Space locks it";
                }

                return new PanelRow(
                    text: () => $"{State()}. {Hint()}",
                    adjust: direction =>
                    {
                        string type = Name().ToLowerInvariant();
                        if (!General())
                        {
                            return "Only the general can change shares.";
                        }

                        // The root reason first: unlocking a single-holder share changes nothing.
                        if (!Adjustable())
                        {
                            string reason = $"{WhyFixed(type)}, so there is no share to move.";
                            return NobodyIsOne()
                                ? reason
                                : $"{reason} Give another formation {type} with Left and Right on its row, and the shares become adjustable.";
                        }

                        if (Locked())
                        {
                            return "This share is locked. Space unlocks it.";
                        }

                        int weight = ReflectionAccess.ReadProperty<int>(classVm, "Weight", log);
                        int target = Math.Max(0, Math.Min(100, weight + direction * 5));
                        ReflectionAccess.WriteProperty(classVm, "Weight", target, log);
                        return State();
                    },
                    activateForResult: () =>
                    {
                        bool locked = !Locked();
                        ReflectionAccess.WriteProperty(classVm, "IsLocked", locked, log);
                        return StateWords.ShareLockedOrUnlocked(locked);
                    },
                    item: () => classVm,
                    marks: RowMarks.Scale,
                    identity: classVm);
            }

            PanelRow HeroRow(object hero)
            {
                return new PanelRow(
                    text: () =>
                    {
                        string text = HeroName(hero);
                        if (ReflectionAccess.ReadProperty<bool>(hero, "IsMainHero", log))
                        {
                            text += ", " + ShortWords.You();
                        }

                        bool selected = ReflectionAccess.ReadProperty<bool>(hero, "IsSelected", log);
                        if (selected)
                        {
                            text += ", " + RowWords.Selected();
                        }

                        // Disabled rows carry the game's reason instead of a hint.
                        if (!ReflectionAccess.ReadProperty<bool>(hero, "IsDisabled", log))
                        {
                            text += selected ? ". Space deselects" : ". Space selects";
                        }

                        return text;
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(hero, "ExecuteSelection", log),
                    disabled: () => ReflectionAccess.ReadProperty<bool>(hero, "IsDisabled", log),
                    disabledReason: () => "Only the general can assign other heroes.",
                    item: () => hero,
                    identity: hero);
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                bool general = ReflectionAccess.ReadProperty<bool>(viewModel, "IsPlayerGeneral", log);
                rows.Add(new PanelRow(
                    text: () => general
                        ? "You command this battle."
                        : "You are not the general: select yourself and choose the formation you will fight in.",
                    identity: "general"));
                rows.Add(new PanelRow(
                    text: () =>
                    {
                        int selected = SelectedCount();
                        if (selected == 0)
                        {
                            return "Selected heroes: none";
                        }

                        string last = HeroName(ReflectionAccess.ReadProperty<object>(
                            viewModel, "LastSelectedHeroItem", log));
                        return (selected == 1
                            ? $"Selected heroes: 1, {last}"
                            : $"Selected heroes: {selected}, last {last}") + ". Space clears the selection";
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, "ExecuteClearHeroSelection", log),
                    identity: "selected heroes"));

                foreach (string half in new[] { "FormationsFirstHalf", "FormationsSecondHalf" })
                {
                    foreach (object formation in ReflectionAccess.ReadList(viewModel, half, log))
                    {
                        // A formation heads its share rows: a stop for the heading key.
                        rows.Add(FormationRow(formation).Marked(RowMarks.SectionStart));
                        if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                        {
                            continue;
                        }

                        foreach (object classVm in ReflectionAccess.ReadList(formation, "Classes", log))
                        {
                            // The second slot of a single-type formation is unset: the
                            // sighted slider is hidden (prefab IsHidden="@IsUnset"), and
                            // the 1.4.8 enum spells the value "Unset" (aliasing
                            // NumberOfAllFormations) — the game's own flag decides.
                            string? className = ReflectionAccess.ReadProperty<object>(classVm, "Class", log)?.ToString();
                            if (ReflectionAccess.ReadProperty<bool>(classVm, "IsUnset", log)
                                || className == null || className == "NumberOfAllFormations" || className == "Unset")
                            {
                                continue;
                            }

                            rows.Add(ClassRow(classVm));
                        }
                    }
                }

                var heroes = ReflectionAccess.ReadList(viewModel, "UnassignedHeroes", log);
                rows.Add(PanelRow.Heading(() => $"Heroes to assign: {heroes.Count}", identity: "heroes to assign"));
                foreach (object hero in heroes)
                {
                    if (ReflectionAccess.ReadProperty<bool>(hero, "IsShown", log))
                    {
                        rows.Add(HeroRow(hero));
                    }
                }

                rows.Add(new PanelRow(
                    text: () => $"{Text(viewModel, "AutoDeployText")}. Resets every formation to the game's automatic arrangement",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteAutoDeploy", log),
                    identity: "auto deploy"));
                rows.Add(new PanelRow(
                    text: () => $"{Text(viewModel, "BeginMissionText")}. Begins the battle",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteBeginMission", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanStartMission", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                        viewModel, "MissingFormationsHint.HintText", log),
                    identity: "begin"));
                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>Mission surfaces: battle deployment, the tournament lobby, board games, the scoreboard, battle orders, and name markers.</summary>
        /// <param name="boardGame">The board game's side of the game: its board, and its moves (round 142).</param>
        private static void RegisterMissions(
            ScreenDescriptorRegistry registry, ModSettings settings, IBoardGame boardGame,
            Func<OrderPanel?>? readOrderPanel, Func<AreaEdge?>? readAreaEdge, KeyBindings keys)
        {
            // The mission name markers (movie 'NameMarker': the Alt-hold labels over
            // people, doors, workshops and alleys, quest icons included — decompile-
            // verified MissionNameMarkerVM). A silent companion: the quest-marker
            // navigation source reads its targets and quest flags; never navigated.
            // Targets populate on the marker system's first tick regardless of Alt.
            registry.Register(
                "SandBox.ViewModelCollection.Missions.NameMarker.MissionNameMarkerVM",
                new ScreenDescriptor("Name markers")
                {
                    CompanionName = NameMarkerCompanion,
                });

            // Pre-battle deployment / Order of Battle (movie 'OrderOfBattle', appears
            // once the party has 20+ troops), the full pass (round 67): formations with
            // class, count, captain and hero troops; class percentage sub-rows; the
            // hero pool; auto-deploy and begin as the last rows. CORRECTION to round 58:
            // the view's Confirm/AutoDeploy hotkeys only fire with a gamepad
            // (AreHotkeysEnabled requires Input.IsGamepadActive, decompile-verified),
            // so Enter is OURS here — it activates the focused row, and End then Enter
            // begins the battle. Escape is the game's: it clears the hero selection.
            // Round 150, the owner's note 4: the game loads this screen for every battle and
            // shows it only where the player can deploy, under IsEnabled, which the prefab
            // binds its root's IsVisible to (OrderOfBattleVM.Initialize sets it, and
            // OnDeploymentFinalized clears it; decompile- and prefab-verified v1.5.7). In the
            // tutorial's battles it came and went unseen, and its hint spoke of formations
            // that were not there.
            registry.Register(
                "SandBox.ViewModelCollection.SPOrderOfBattleVM",
                new ScreenDescriptor("Battle deployment")
                {
                    ShownProperty = "IsEnabled",
                    // Round 150, the owner's choice (F8): Enter on Ready began the battle, and
                    // its release also opened the game's event log, which the game opens on
                    // Enter in every fight. While the screen is shown, Enter is the mod's alone.
                    TakesScreenKeys = true,
                    AttachHint = "Up and down browse formations and heroes; each row says what its keys do. "
                        + "Space on a hero selects it; Space on a formation makes the selected hero "
                        + "its captain. Ctrl plus Space adds selected heroes as hero troops, or removes a captain. "
                        + "Left and Right change a formation's troop type, or a type's percentage. "
                        + "{Period} reads details. End then Enter begins the battle.",
                    CustomListSource = CreateOrderOfBattleSource,
                    AnnounceCurrentAfterActivate = true,
                    // U is the campaign fleet key inside missions (round 70): the game
                    // answers every press with its refusal, so this screen leaves it alone.
                    SuppressBareAlternateAction = true,
                    // Period: the sighted hover — a hero's captaincy skills, a formation's
                    // composition (BasicTooltipViewModel delegates); a share row's only
                    // hover text is the lock button's hint.
                    ItemInspect = (item, log) =>
                    {
                        if (item.GetType().Name == "OrderOfBattleFormationClassVM")
                        {
                            return ReflectionAccess.ReadPropertyAsText(item, "LockWeightHint.HintText", log);
                        }

                        object? tooltip = ReflectionAccess.ReadProperty<object>(item, "Tooltip", log);
                        return TooltipReader.ReadBasicTooltip(tooltip, log);
                    },
                    ItemEncyclopediaLink = (item, log) =>
                        item.GetType().Name == "OrderOfBattleHeroItemVM"
                            ? ReflectionAccess.ReadProperty<string>(item, "Agent.Character.EncyclopediaLink", log)
                            : null,
                });

            // Tavern board games (movie 'BoardGame', SandBox.ViewModelCollection.BoardGame
            // .BoardGameVM — the game hosts' Tablut, Seega, Puluc, Konane, MuTorere and
            // BaghChal; the "In and Out" quest's match included). The VM carries only the
            // turn, dice and rules; the board itself is read live from the mission's
            // MissionBoardGameLogic, and a move commits through the game's own
            // SelectedUnit + MovePawnToTile sequence — exactly what the mouse handler
            // and the AI run (decompile-verified). Round 78 (user design): the board is
            // a GRID — arrows walk the squares chess-style, every square says what is on
            // it, Space selects a pawn and then a marked square to move — and the
            // controls (status, dice, rules, forfeit) are the list behind Slash. The
            // turn text re-announces on every switch with the board changes since the
            // last announcement (the opponent's move made audible); Escape is the
            // game's forfeit, with its confirm inquiry. Round 90 (user report): the turn
            // switches no longer repeat the screen's title ("Board game. Opponent's Turn.
            // You moved from C2 to B2."); the title stays at the start, on Home, and on
            // the controls list's header. Round 94 (the user's go-ahead): a move is said
            // once — the game's own "You move a pawn." and "Your opponent moves a pawn."
            // messages are muted while the board is up, and the turn line no longer
            // repeats the move Space just announced. Revertible: BoardGameRepeatsMoves in
            // settings.txt brings both back. Round 142: the board and its moves come
            // through the board game's side of the game, handed in.
            bool repeatsMoves = settings.BoardGameRepeatsMoves;
            registry.Register(
                "SandBox.ViewModelCollection.BoardGame.BoardGameVM",
                new ScreenDescriptor("Board game")
                {
                    AnnounceProperties = new[] { "TurnOwnerText" },
                    // Round 95 (the user's ask): what happened comes first, then whose turn
                    // it is ("Opponent moved from A2 to A1. Your Turn."), then the dice.
                    AnnounceLead = (viewModel, log) => BoardGameNarration.AnnounceLead(viewModel, log, boardGame, repeatsMoves),
                    AnnounceBody = BoardGameNarration.AnnounceBody,
                    MutedMessageTextIds = repeatsMoves
                        ? Array.Empty<string>()
                        : BoardGameNarration.MoveMessageTextIds,
                    ReannounceOnPropertyChange = new[] { "TurnOwnerText", "DiceResult" },
                    ScreenNameSpeech = ScreenNameSpeech.NotOnChanges,
                    // Round 91: the turn text arrives after the board loads; the opening
                    // says "Board game" and the first turn completes it with the hint.
                    IntroductionWaitsForContent = true,
                    AttachHint = BoardGameNarration.Hint,
                    CustomGridSource = (viewModel, log) => BoardGameNarration.CreateGrid(viewModel, log, boardGame),
                    CustomListSource = (viewModel, log) => BoardGameNarration.CreateSource(viewModel, log, boardGame),
                    ItemInspect = (viewModel, log) => BoardGameNarration.Inspect(viewModel, log, boardGame),
                });

            // The battle scoreboard (movie 'SPScoreboard'): loads at battle start, shows
            // on Tab hold and at battle end. Overlay — announces the live snapshot when
            // shown and the result with both sides' numbers when the battle is over
            // (also on Ctrl+O review while visible).
            registry.Register(
                "SandBox.ViewModelCollection.SPScoreboardVM",
                new ScreenDescriptor("Scoreboard")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "IsOver", "ShowScoreboard", "BattleResult" },
                    OverlayShownProperty = "ShowScoreboard",
                    SpeaksOncePerFrame = true,
                    OverlayComposer = ComposeScoreboard,
                });

            // The arena's practice fight: a count is said when it changes, and Ctrl+O reads the
            // whole panel. The flag is declared so that the frame in which the panel comes up is
            // looked at too: the counts of that frame are where the round starts. It has no key
            // of its own: in the arena the game's Tab asks whether to give up the fight.
            registry.Register(
                "SandBox.ViewModelCollection.Missions.MissionArenaPracticeFightVM",
                new ScreenDescriptor("Practice fight")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "IsPlayerPracticing", "OpponentsBeatenText", "OpponentsRemainingText" },
                    OverlayLines = PracticePanelLines,
                });

            // What to do in a raid on a hideout and in a prison break.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Missions.Objective.MissionObjectiveVM",
                new ScreenDescriptor("Mission objective")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[]
                    {
                        "IsEnabled", "Title", "Description", "HasProgress", "CurrentProgress", "RequiredProgress",
                    },
                    OverlayLines = MissionObjectiveLines,
                    OverlayLinesSaidAtFirst = true,
                });

            // Outside the scene's area: ten seconds to come back in.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.BoundaryCrossingVM",
                new ScreenDescriptor("Edge of the area")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "Show", "Countdown" },
                    OverlayLines = (viewModel, log) => AreaEdgeLines(viewModel, log, readAreaEdge),
                    OverlayLinesSaidAtFirst = true,
                    OverlayLinesGone = (viewModel, log) => AreaEdgeGone(log, readAreaEdge),
                    OverlayLinesCutIn = true,
                });

            // The battle order UI (movies 'OrderBar'/'OrderRadial', both binding
            // MissionOrderVM): an overlay — battles must keep WASD and the game's own
            // F-keys untouched. The attach announcement lists the order sets with their
            // keys; set openings and order executions narrate via the order system's
            // static events (subscribed in AccessMissionBehavior).
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM",
                new ScreenDescriptor(OrdersOverlayName)
                {
                    IsOverlay = true,
                    // The game loads the panel as the scene comes up, with no troop in it yet. At
                    // the deployment's end they stand, and every battle has one, seen or not: the
                    // game then loads its bar anew, or only takes its mark off the radial menu.
                    ReannounceOnPropertyChange = new[] { "IsDeployment" },
                    SpeaksOncePerFrame = true,
                    OverlayComposer = (viewModel, log) => ComposeOrderSets(viewModel, log, readOrderPanel, keys, askedFor: false),
                    OverlayReview = (viewModel, log) => ComposeOrderSets(viewModel, log, readOrderPanel, keys, askedFor: true),
                    // The order "Transfer" opens a popup inside this same movie: a slider for
                    // how many troops go, and the formations to send them to. Its flag is on
                    // the troop controller, a child view model, whose changes are routed here.
                    ChildViewModelProperties = new[] { "TroopController" },
                    OverlaySession = ("TroopController.IsTransferActive", new ScreenDescriptor("Transfer troops")
                    {
                        AnnounceProperties = new[] { "TroopController.TransferTitleText" },
                        AttachHint = OrderTransferHint,
                        CustomListSource = CreateOrderTransferSource,
                        SuppressEnterActivation = true,
                        DoneButton = new DoneButton
                        {
                            EnabledProperty = "TroopController.IsTransferValid", TextProperty = "TroopController.AcceptText",
                            HintProperty = null, OwnReason = NoTransferTarget,
                        },
                        AdjustMagnitudes = true,
                        SessionClosedAnnouncement = "Transfer closed.",
                    }),
                });

            // The tournament lobby (movie 'Tournament', a layer on the arena mission;
            // field round 61: joining a tournament led to a silent screen of betting
            // and fighters). Prize, round, fighters by team, the bet row (Left/Right
            // set the wager, Space places it — the game's own ExecuteBet; the sighted
            // bet window is skipped, its Confirm mapping never engages), and the
            // game's own action buttons. While a match runs the game hides this layer:
            // the context goes unavailable, combat keys take over, and the lobby
            // returns when the round ends (ActiveRoundIndex re-announces it).
            registry.Register(
                "SandBox.ViewModelCollection.Tournament.TournamentVM",
                new ScreenDescriptor("Tournament")
                {
                    AnnounceProperties = new[] { "TournamentTitle", "IsOver?WinnerIntro" },
                    ReannounceOnPropertyChange = new[] { "ActiveRoundIndex", "IsOver" },
                    AttachHint = "Up and down browse the prize, fighters, bet, and actions. "
                        + "Space activates a row. Left and Right adjust the bet. "
                        + "Fights use the normal combat keys.",
                    CustomListSource = CreateTournamentSource,
                    AnnounceCurrentAfterActivate = true,
                });
        }
    }
}
