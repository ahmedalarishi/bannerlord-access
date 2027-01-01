using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BannerlordAccess.Tests.Narration;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// Every name of the game's that the adapters, the hooks and the start write as text, held to
    /// the type that has it (round 178). The compiler does not see such a name, and few of these
    /// types have a stand-in that is held to the game. So each name has a row here, and one that a
    /// game update takes away fails on the build after the version is raised.
    ///
    /// The rows cannot fall behind the code. Every text in these files is looked at wherever it
    /// stands, so a constant counts, and a name that is handed on. Where its last part is a name
    /// that the game has, the file needs a row for it, and a row needs its name in the file. So does
    /// what a patch takes of the game's method: Harmony looks for it there by the same name, and where
    /// there is none the patch is not put on.
    ///
    /// Not seen is a name that the game has nowhere (GameMembersTests finds it where it stands in
    /// the call itself); one in a line for the log, right behind the log or between square
    /// brackets; one that is put together from parts; and one that is used once more for something
    /// else, where the file has a row for it already. A name that comes from another file is held
    /// with that file: the screens' by KnownScreensContractTests, the tour's by TourStopsContractTests.
    /// </summary>
    public sealed class GameNamesAsTextTests : IDisposable
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private const string ViewModels = "TaleWorlds.CampaignSystem.ViewModelCollection.";
        private const string Markers = "SandBox.ViewModelCollection.Missions.NameMarker.";
        private const string Integrity = "SandBox.CampaignBehaviors.DumpIntegrityCampaignBehavior";
        private const string Achievements = "StoryMode.GameComponents.CampaignBehaviors.AchievementsCampaignBehavior";

        /// <summary>In the place of a type: the words are no name of the game's there, though the game has such a name somewhere.</summary>
        private const string NotTheGames = "";

        /// <summary>
        /// A file, a type of the game's, and the names of it that the file writes: a value, a path of
        /// values, a method with the number of things it takes, and behind that the names of those that a
        /// patch takes, or the type's own name. A private member stands with the type that declares it: a
        /// type is not asked for its bases' private ones.
        /// </summary>
        private static readonly (string File, string Type, string Names)[] Rows =
        {
            ("AgentStatusReader", "SandBox.Missions.AgentBehaviors.FollowAgentBehavior", "FollowAgentBehavior _selectedAgent"),
            ("AgentStatusReader", "SandBox.Missions.AgentBehaviors.EscortAgentBehavior", "EscortAgentBehavior EscortedAgent TargetAgent"),
            ("AgentStatusReader", "SandBox.Missions.AgentBehaviors.IdleAgentBehavior", "IdleAgentBehavior"),
            ("AgentStatusReader", "SandBox.Missions.AgentBehaviors.WalkingBehavior", "WalkingBehavior"),
            ("AgentStatusReader", "SandBox.Objects.Usables.Chair", "ChairType"),
            ("AgentStatusReader", "SandBox.Objects.Usables.Chair+SittableType", "Log Sofa Ground"),
            ("AgentStatusReader", "SandBox.Objects.AnimationPoints.AnimationPoint", "AnimationPoint LoopStartAction RightHandItem LeftHandItem _pairState GetPairEntityUsers(0)"),
            ("AgentStatusReader", "SandBox.Objects.AnimationPoints.AnimationPoint+PairState", "Pair"),
            ("AgentStatusReader", "SandBox.Objects.AnimationPoints.ChairUsePoint", "ChairUsePoint"),
            ("AgentStatusReader", "SandBox.CampaignAgentComponent", "CampaignAgentComponent AgentNavigator"),
            ("AgentStatusReader", "SandBox.AgentNavigator", "GetActiveBehavior(0)"),

            ("ArmyPanelAdapter", "SandBox.View.Map.MapScreen", "_armyOverlay"),
            ("ArmyPanelAdapter", "SandBox.GauntletUI.Map.GauntletMapOverlayView", "_overlayDataSource"),

            ("BoardGameAdapter", "TaleWorlds.MountAndBlade.Mission", "MissionBehaviors"),
            ("BoardGameAdapter", "SandBox.BoardGames.MissionLogics.MissionBoardGameLogic", "MissionBoardGameLogic Board"),
            ("BoardGameAdapter", "SandBox.BoardGames.BoardGameBase", "IsReady InPreMovementStage PlayerTurn Tiles PlayerOneUnits PlayerTwoUnits CalculateValidMoves(1)"),
            ("BoardGameAdapter", "SandBox.BoardGames.BoardGameBase", "SelectedUnit MovePawnToTile(4) SetPawnCaptured(2) EndTurn(0)"),
            ("BoardGameAdapter", "SandBox.BoardGames.PlayerTurn", "PlayerOne PlayerOneWaiting"),
            ("BoardGameAdapter", "SandBox.BoardGames.Move", "GoalTile"),
            ("BoardGameAdapter", "SandBox.BoardGames.Pawns.PawnBase", "Captured"),
            ("BoardGameAdapter", "SandBox.BoardGames.Tiles.TileBase", "PawnOnTile"),
            ("BoardGameAdapter", "SandBox.BoardGames.Tiles.TileMuTorere", "TileMuTorere X"),

            // Asked of every board, and of every tile: a board of one row has no Y, and Konane alone has pawns to take away first.
            ("BoardGameAdapter", "SandBox.BoardGames.Tiles.Tile2D", "X Y"),
            ("BoardGameAdapter", "SandBox.BoardGames.BoardGameKonane", "RemovablePawns UnFocusRemovablePawns(0)"),

            ("FocusPromptReader", "TaleWorlds.MountAndBlade.CombatHotKeyCategory", "CombatHotKeyCategory"),
            ("GameKeyboardFilter", "TaleWorlds.InputSystem.Input", "_inputManager"),
            ("GameLocation", "TaleWorlds.CampaignSystem.CharacterCreationContent.CharacterCreationState", "CharacterCreationState"),
            ("GameLocation", "TaleWorlds.MountAndBlade.InitialState", "InitialState"),

            ("ItemPopupAdapter", ViewModels + "Inventory.SPInventoryVM", "_currentCharacter _getItemUsageSetFlags"),
            ("ItemPopupAdapter", "TaleWorlds.Core.ViewModelCollection.ItemVM", "ItemRosterElement.EquipmentElement"),
            ("ItemStatsAdapter", "TaleWorlds.Core.ViewModelCollection.ItemVM", "ItemRosterElement.EquipmentElement"),
            ("ItemStatsAdapter", "TaleWorlds.CampaignSystem.BarterSystem.Barterables.ItemBarterable", "ItemRosterElement.EquipmentElement"),
            ("ItemStatsAdapter", ViewModels + "WeaponCrafting.Smelting.SmeltingItemVM", "EquipmentElement"),
            ("ItemStatsAdapter", ViewModels + "WeaponCrafting.WeaponDesign.CraftingPieceVM", "CraftingPiece"),

            ("MapLookupAdapter", "SandBox.View.Map.MapScreen", "IsCameraLockedToPlayerParty(0) FastMoveCameraToMainParty(0) MapCameraView"),
            ("MapLookupAdapter", "SandBox.View.Map.MapCameraView", "_cameraTarget CurrentCameraFollowMode IdealCameraTarget SetCameraMode(1)"),
            ("MapLookupAdapter", "SandBox.View.Map.MapCameraView", "CameraDistance TargetCameraDistance MaximumCameraHeight"),
            ("MapLookupAdapter", "SandBox.View.Map.MapCameraView+CameraFollowMode", "MoveToPosition FollowParty"),
            ("MapLookupAdapter", "TaleWorlds.CampaignSystem.GameComponents.DefaultPartySpeedCalculatingModel", "MovingAtForestEffect MovingAtWaterEffect MovingInDesertEffect"),
            ("MapLookupAdapter", NotTheGames, "Invalid"), // how the game writes ground that has no name

            ("MapNoticesAdapter", "SandBox.View.Map.MapScreen", "IsInMenu MapNotificationView"),
            ("MapNoticesAdapter", "SandBox.GauntletUI.Map.GauntletMapNotificationView", "_dataSource"),
            ("MapNoticesAdapter", ViewModels + "Map.MapNotificationTypes.MapNotificationItemBaseVM", "_onInspect"),
            ("MapNoticesAdapter", NotTheGames, "text title"), // for the log
            ("MapTravelAdapter", "SandBox.View.Map.MapScreen", "MapState MapCameraView"),
            ("MapTravelAdapter", "SandBox.View.Map.MapCameraView", "ProcessCameraInput"),
            ("MapTravelAdapter", NotTheGames, "none Engage"), // for the log
            ("PassageNavTargetSource", "SandBox.Objects.PassageUsePoint", "PassageUsePoint ToLocation"),
            ("PassageNavTargetSource", NotTheGames, "passage"), // in the id that the mod gives a door

            ("QuestMarkerNavTargetSource", Markers + "MissionNameMarkerVM", "Targets"),
            ("QuestMarkerNavTargetSource", Markers + "MissionNameMarkerTargetBaseVM", "Name Quests IsQuestMainStory IsTracked"),
            ("QuestMarkerNavTargetSource", Markers + "MissionNameMarkerTargetVM`1", "Target"),
            ("QuestMarkerNavTargetSource", Markers + "Targets.MissionGenericMarkerTargetVM", "_position"),
            ("QuestMarkerNavTargetSource", Markers + "Targets.MissionBasicAreaIndicatorMarkerTargetVM", "_position"),
            ("QuestMarkerNavTargetSource", Markers + "Targets.MissionWorkshopNameMarkerTargetVM", "_signPosition"),
            ("QuestMarkerNavTargetSource", ViewModels + "Quests.QuestMarkerVM", "QuestMarkerType"),
            ("QuestMarkerNavTargetSource", "TaleWorlds.Engine.ScriptComponentBehavior", "GameEntity"),
            ("QuestMarkerNavTargetSource", "TaleWorlds.Engine.WeakGameEntity", "GlobalPosition"),
            ("QuestMarkerNavTargetSource", "TaleWorlds.MountAndBlade.Objects.AreaMarker", "GetPosition(0)"),

            ("SceneObjectIdentity", "SandBox.Objects.Usables.Chair", "Chair"),
            ("SceneObjectIdentity", "SandBox.Objects.Usables.Passage", "Passage"),
            ("TextCaretAdapter", "TaleWorlds.GauntletUI.BaseTypes.EditableTextWidget", "_editableText"),

            ("CampaignStatusAdapter", NotTheGames, "location"), // for the log
            ("ConsoleGameAdapter", NotTheGames, "Close"), // the game's word on a button, behind the id of its text
            ("ItemNavTargetSource", NotTheGames, "item"), // in the id that the mod gives a thing that lies about
            ("MountNavTargetSource", NotTheGames, "Mount"), // the mod's word for a horse without a name
            ("NearbyInteractableSource", NotTheGames, "Mount"), // the same
            ("OpenAlDevice", NotTheGames, "X"), // how a number is written
            ("TrainingFieldNavTargetSource", NotTheGames, "Target"), // the mod's word for what is shot at

            ("AchievementPatches", Integrity, Integrity + " CheckIfModulesAreDefault(1:unofficialModulesCode)"),
            ("AchievementPatches", Achievements, Achievements + " CheckAchievementSystemActivity(1) _deactivateAchievements"),
            ("AchievementPatches", NotTheGames, "False"), // an answer that the game writes as text too
            ("ClickRecord", "TaleWorlds.GauntletUI.EventManager", "LatestMouseDownWidget LatestMouseUpWidget"),
            ("EncyclopediaSearchFieldFocus", "TaleWorlds.GauntletUI.BaseTypes.Widget", "EventFired(2)"),
            ("EncyclopediaSearchFieldFocus", NotTheGames, "MouseDown"), // an event that the game writes as text too
            ("GameActions", "TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaManager", "_executeLink"),
            ("GauntletLayerMoviePatches", "TaleWorlds.Engine.GauntletUI.GauntletLayer", "LoadMovie(2:movieName,dataSource) ReleaseMovie(1:identifier)"),
            ("MovieButtons", "TaleWorlds.GauntletUI.BaseTypes.ButtonWidget", "HandleClick(0)"),
            ("SceneAttackTiming", NotTheGames, "AttackUp AttackDown AttackLeft AttackRight"), // for the log
            ("SceneInteraction", "SandBox.Objects.AnimationPoints.ChairUsePoint", "ChairUsePoint"),
            ("SceneOrders", NotTheGames, "Orders"), // a list of the mod's own
            ("SubModule", NotTheGames, "Logs"), // a folder
        };

        /// <summary>
        /// What the reader of the texts leaves out and a patch names by: each text in its attribute, and a
        /// private field that it takes as a parameter, which Harmony knows by three underscores in front.
        /// </summary>
        private static readonly Regex NamedByAPatch = new Regex(@"(?<=\[HarmonyPatch\([^\]]*)""(?<name>[\w.+]+)""|\b___(?<name>\w+)");

        /// <summary>A method that Harmony is given, by its name or because it takes one of Harmony's own words, which begin with two underscores.</summary>
        private static readonly Regex APatch = new Regex(@"\bstatic \w+ (?:\w*(?:Prefix|Postfix)|\w+(?=\([^{;=]*\b__))\((?<takes>[^{;=]*)\)");

        /// <summary>The name of a thing that a method takes, behind its type. None of Harmony's words.</summary>
        private static readonly Regex TakenByName = new Regex(@"(?<=[\w>?\])]\s)(?!__)\w+(?=\s*(?:,|$))");

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        // ---- the real files ----

        [Fact]
        public void What_a_row_names_the_game_has()
        {
            Problems.AssertNone(Rows.Where(row => row.Type != NotTheGames).SelectMany(row => MissingIn(row.File, row.Type, row.Names)));
        }

        [Fact]
        public void A_name_of_the_games_in_one_of_these_files_has_a_row_and_a_row_has_its_name_in_the_file()
        {
            Dictionary<string, string> code = RepositoryTree.ModSourceFiles(RepositoryTree.Root)
                .Where(RepositoryTree.NeedsTheGame)
                .ToDictionary(name => Path.GetFileNameWithoutExtension(name), RepositoryTree.Text);
            ILookup<string, string> rows = Rows.ToLookup(row => row.File, row => row.Names);

            Problems.AssertNone(code.Keys.Union(rows.Select(file => file.Key))
                .SelectMany(file => Differences(file, code.TryGetValue(file, out string? text) ? text : string.Empty, rows[file])));
        }

        // ---- the check can fail ----

        [Theory]
        [InlineData("SandBox.View.Map.NoSuchScreen", "MapState")]
        [InlineData("SandBox.View.Map.MapScreen", "NoSuchMemberOnTheMap")]
        [InlineData("SandBox.View.Map.MapScreen", "GauntletMapOverlayView")] // a type, and another one
        [InlineData("SandBox.Objects.AnimationPoints.ChairUsePoint", "_pairState")] // its base has it, and keeps it private
        [InlineData("SandBox.BoardGames.BoardGameBase", "EndTurn")] // a method is no value
        [InlineData("SandBox.BoardGames.BoardGameBase", "EndTurn(1)")]
        [InlineData("TaleWorlds.Engine.GauntletUI.GauntletLayer", "LoadMovie(2:movieName,noSuchThing)")]
        [InlineData("TaleWorlds.Engine.GauntletUI.GauntletLayer", "LoadMovie(3:movieName,dataSource)")]
        [InlineData("TaleWorlds.Core.ViewModelCollection.ItemVM", "ItemRosterElement.NoSuchPart")]
        public void A_row_whose_name_the_type_does_not_have_is_told(string type, string name)
        {
            Assert.Contains(type, Assert.Single(MissingIn("AnAdapter", type, name)));
        }

        /// <summary>
        /// In a constant, in a call over some lines, handed to a method of the mod's, and where a patch
        /// names it. One in a comment or in a line for the log reads nothing of the game's.
        /// </summary>
        [Fact]
        public void A_name_of_the_games_is_found_wherever_it_is_written()
        {
            const string Code = @"
                // ReflectionAccess.ReadProperty<bool>(screen, ""IsInMenu"", _log)
                private const string State = ""MapState"";

                [HarmonyPatch(""SandBox.Objects.Usables.Chair+SittableType"", ""LoadMovie"")]
                private static void Before(ref bool ____deactivateAchievements)
                {
                    _log.Warn(""MapCameraView"");
                    Read(""_editableText"", ""NoNameOfTheGamesAtAll"");
                    ReflectionAccess.ReadProperty<object>(
                        item,
                        ""ItemRosterElement.EquipmentElement"",
                        _log);
                }

                private static bool AskFirst(
                    BoardGameBase __instance, ref (bool, bool) __result,
                    MoveList moves) => Ask(__instance, moves);

                private static void Postfix(ref string word) { }
                private static void Read(string path) { }";

            Assert.Equal(new[] { "moves", "word" }, TakenByAPatchIn(Code));
            Assert.Equal(
                new[]
                {
                    "ItemRosterElement.EquipmentElement", "LoadMovie", "MapState", "SandBox.Objects.Usables.Chair+SittableType", "_deactivateAchievements", "_editableText",
                },
                NamesIn(Code).OrderBy(name => name, StringComparer.Ordinal));
        }

        [Fact]
        public void A_name_without_a_row_and_a_row_without_its_name_are_told()
        {
            Assert.Equal(
                new[]
                {
                    "AnAdapter writes \"MapState\" as text, and the game has such a name. It needs a row with the type that has it, or with NotTheGames.",
                    "AnAdapter has a patch that takes \"picture\", and Harmony looks for it by that name in the game's method. Its row needs it, as in LoadMovie(2:movieName,dataSource).",
                    "AnAdapter does not write \"EndTurn\", which a row has.",
                    "AnAdapter does not write \"place\", which a row has.",
                },
                Differences(
                    "AnAdapter",
                    "Read(\"MapState\", \"IsInMenu\"); static void Prefix(string title, int picture) { }",
                    new[] { "IsInMenu EndTurn(2:title,place)" }));
        }

        // ---- the two sides ----

        private IEnumerable<string> MissingIn(string file, string typeName, string names)
        {
            Type? type = _game.Assemblies.Select(assembly => assembly.GetType(typeName)).FirstOrDefault(found => found != null);
            return type == null
                ? new[] { $"{file}: the game has no type {typeName}." }
                : names.Split(' ').Where(name => !Has(type, name)).Select(name => $"{file}: {typeName} has no {name}.");
        }

        private static bool Has(Type type, string name)
        {
            string[] call = PartsOf(name);
            if (call.Length > 1)
            {
                return type.GetMember(call[0], MemberTypes.Method, Members).Cast<MethodInfo>()
                    .Select(method => method.GetParameters().Select(taken => taken.Name).ToList())
                    .Any(takes => $"{takes.Count}" == call[1] && call.Skip(2).All(takes.Contains));
            }

            Type? at = type;
            foreach (string part in name.Split('.'))
            {
                at = at?.GetProperty(part, Members)?.PropertyType ?? at?.GetField(part, Members)?.FieldType;
            }

            return at != null || name == type.Name || name == type.FullName;
        }

        /// <summary>A method's name, the number of things it takes, and the names of those that a patch takes. Any other name is one part.</summary>
        private static string[] PartsOf(string name) => name.TrimEnd(')').Split('(', ':', ',');

        private static IEnumerable<string> Differences(string file, string code, IEnumerable<string> rows)
        {
            IReadOnlyList<string> written = NamesIn(code);
            IReadOnlyList<string> taken = TakenByAPatchIn(code);
            List<string> held = rows.SelectMany(names => names.Split(' ')).SelectMany(PartsOf).Where(part => !char.IsDigit(part[0])).ToList();
            return written.Except(held)
                .Select(name => $"{file} writes \"{name}\" as text, and the game has such a name. It needs a row with the type that has it, or with {nameof(NotTheGames)}.")
                .Concat(taken.Except(held).Select(name => $"{file} has a patch that takes \"{name}\", and Harmony looks for it by that name in the game's method. Its row needs it, as in LoadMovie(2:movieName,dataSource)."))
                .Concat(held.Except(written).Except(taken).Select(name => $"{file} does not write \"{name}\", which a row has."));
        }

        private static IReadOnlyList<string> TakenByAPatchIn(string code) =>
            APatch.Matches(code).Cast<Match>()
                .SelectMany(patch => TakenByName.Matches(patch.Groups["takes"].Value).Cast<Match>())
                .Select(taken => taken.Value)
                .ToList();

        /// <summary>The texts of a file that are a name of the game's, or a path to one.</summary>
        private static IReadOnlyList<string> NamesIn(string code) =>
            GameFacingText.TextsIn(code).Select(text => text.Words)
                .Concat(NamedByAPatch.Matches(code).Cast<Match>().Select(patch => patch.Groups["name"].Value))
                .Where(text => GameMembersTests.Known.Value.Contains(text.Split('.', '+').Last()))
                .Distinct()
                .ToList();
    }
}
