using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The town management screen as one browsable list (round 152): "Manage town" in the town
    /// menu, "Manage castle" in the castle menu (TownManagementVM and the TownManagement
    /// prefabs, read from the game's code, v1.5.7). Top to bottom as the screen shows it: the
    /// shops and the consumption (a town's only), the villages, the governor, the eight
    /// numbers, the reserve, the projects, the daily defaults, the queue, and Done. Every
    /// change holds at once, as in the game; the game's Done only applies it again.
    /// The governor's row opens the game's own list of governors (GovernorRows).
    /// </summary>
    internal sealed class TownManagementList : ScreenRows
    {
        /// <summary>
        /// The kind of the number that is the town's construction: DescriptionType.Production
        /// of TownManagementDescriptionItemVM, read from the game's code, v1.5.7.
        /// </summary>
        internal const int ConstructionKind = 1;

        /// <summary>The drop target that ExecuteChangeQueueOrder acts for (SettlementProjectSelectionVM, v1.5.7).</summary>
        private const string QueueTag = "CurrentDevelopmentQueue";

        private readonly object _town;
        private readonly IGameTooltips _tooltips;

        internal TownManagementList(object town, LogService log, IGameTooltips tooltips)
            : base(log)
        {
            _town = town;
            _tooltips = tooltips;
        }

        private object? Projects => Read(_town, "ProjectSelection");

        private object? Reserve => Read(_town, "ReserveControl");

        /// <summary>The rows, made anew from the screen at each read.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            if (Is(_town, "IsTown"))
            {
                rows.Add(PanelRow.Heading(() => Text(_town, "ShopsInSettlementText"), identity: "shops"));
                rows.AddRange(List(_town, "Shops").Select(shop => Picture(shop, "ShopName", () => Is(shop, "IsEmpty") ? null : Read(shop, "_workshop"))));

                rows.Add(Line("consumption", Consumption, Details(() => Tooltip(_town, "ConsumptionTooltip"))));
            }

            rows.Add(PanelRow.Heading(() => Text(_town, "VillagesText"), identity: "villages"));
            rows.AddRange(List(_town, "Villages").Select(village => Picture(village, "Name", () => Read(village, "_village.Settlement"))));

            rows.Add(GovernorRow());
            StartSection(rows, rows.Count - 1);

            int numbers = rows.Count;
            rows.AddRange(List(_town, "MiddleFirstTextList").Concat(List(_town, "MiddleSecondTextList")).Select(NumberRow));
            StartSection(rows, numbers);

            int reserve = rows.Count;
            rows.AddRange(ReserveRows());
            StartSection(rows, reserve);

            object? projects = Projects;
            rows.Add(PanelRow.Heading(() => Text(projects, "ProjectsText"), identity: "projects"));
            rows.AddRange(List(projects, "AvailableProjects").Select(ProjectRow));

            rows.Add(PanelRow.Heading(() => Text(projects, "DailyDefaultsText"), identity: "daily defaults"));
            rows.AddRange(List(projects, "DailyDefaultList").Select(DailyRow));
            rows.Add(Line("daily explanation", () => Text(projects, "DailyDefaultsExplanationText")));

            rows.Add(PanelRow.Heading(() => Text(projects, "QueueText"), identity: "queue"));
            rows.AddRange(List(projects, "CurrentDevelopmentQueue").Select(QueueRow));

            // Under the queue the game shows the daily default's picture alone: its heading's words name it.
            rows.Add(Line(
                "queue default",
                () => LabelValue.Join(Text(projects, "DailyDefaultsText"), Text(projects, "CurrentDailyDefault.Name")),
                Details(() => Panel(Read(projects, "CurrentDailyDefault")))));

            rows.Add(new PanelRow(() => Text(_town, "DoneText"), activate: () => Run(_town, "ExecuteDone"), identity: "done"));
            StartSection(rows, rows.Count - 1);
            return rows;
        }

        /// <summary>
        /// The game's list of governors, a popup over the screen (SettlementGovernorSelectionVM):
        /// "None" first, then the heroes. A choice closes the list, as a click does; one that
        /// changes the governor has the game ask its question, which speaks for itself.
        /// </summary>
        internal List<PanelRow> GovernorRows() =>
            List(_town, "GovernorSelection.AvailableGovernors").Select(choice => new PanelRow(
                () => Text(choice, "Name"),
                activateForResult: () =>
                {
                    Write(_town, "IsSelectingGovernor", false);
                    Run(choice, "OnSelection");
                    return GovernorLine();
                },
                item: Details(() => Tooltip(choice, "GovernorHint")),
                identity: choice)).ToList();

        /// <summary>
        /// The town's consumption, an icon with no words on the screen: its tooltip's title is
        /// the game's word for it (CampaignUIHelper.GetSettlementConsumptionTooltip, v1.5.7).
        /// </summary>
        private string Consumption()
        {
            string? title = TooltipReader.ReadTitle(Read(_town, "ConsumptionTooltip"), Log);
            if (title != null)
            {
                return title;
            }

            Log.WarnOnce("The town's consumption tooltip has no title; its row says the mod's word.");
            return "Consumption";
        }

        /// <summary>
        /// A shop or a village: a picture whose name shows in its hover alone. The hover is the game's
        /// tooltip over the workshop or the settlement itself, and there is none where no workshop
        /// stands (ExecuteBeginHint, ExecuteShowTooltip, read from the game's code, v1.5.7).
        /// </summary>
        private PanelRow Picture(object picture, string namePath, Func<object?> thing) => new PanelRow(
            () => Text(picture, namePath),
            refusal: () => NoActionHere,
            item: Details(() => thing() is object shown ? _tooltips.Over(shown) : null),
            identity: picture);

        /// <summary>
        /// The governor's button: the name, or the game's "None", the list's first choice, where
        /// the button shows only a plus. Grey while a new governor is on the way, with the hover's reason.
        /// </summary>
        private PanelRow GovernorRow() => new PanelRow(
            GovernorLine,
            activate: () => Write(_town, "IsSelectingGovernor", true),
            disabled: () => !Is(_town, "IsGovernorSelectionEnabled"),
            disabledReason: () => Text(_town, "GovernorSelectionDisabledHint.HintText"),
            item: Details(() => Tooltip(_town, "CurrentGovernorTooltip")),
            identity: "governor");

        private string GovernorLine()
        {
            string name = Text(_town, "CurrentGovernor.NameText");
            if (name.Length == 0)
            {
                name = Text(List(_town, "GovernorSelection.AvailableGovernors").FirstOrDefault(), "Name");
            }

            return LabelValue.Join(Text(_town, "GovernorText"), name);
        }

        /// <summary>
        /// One of the eight numbers, as the stat template shows it. The game makes them anew
        /// after every change (RefreshTownManagementStats), so a number is known by its title.
        /// </summary>
        private PanelRow NumberRow(object stat) => new PanelRow(
            () => NumberText(stat),
            refusal: () => NoActionHere,
            item: Details(() => Tooltip(stat, "Hint")),
            identity: ("stat", Text(stat, "Title")));

        private string NumberText(object stat) =>
            KnownScreens.StatText(
                Text(stat, "Title"),
                Number(stat, "Value").ToString(CultureInfo.InvariantCulture),
                Number(stat, "ValueChange"),
                Is(stat, "IsWarning"));

        /// <summary>
        /// The reserve with the game's line under it on what a boost does (round 154, the
        /// owner's word: one row), and the gold to add. The game adds gold in a popup with a
        /// slider, which closes itself on the next frame unless the mouse opened it
        /// (SliderPopupWidget, v1.5.7). So the row sets the slider's amount, on its steps of a
        /// hundred, and Space confirms it as the popup's button does. The answer says the
        /// reserve, and the construction the gold brought.
        /// </summary>
        private IEnumerable<PanelRow> ReserveRows()
        {
            object? reserve = Reserve;
            yield return Line("reserve", () => Said(ReserveLine(reserve), Text(reserve, "ReserveBonusText")));
            yield return new PanelRow(
                () => GoldLine(reserve),
                adjust: direction => StepGold(reserve, direction),
                activateForResult: () =>
                {
                    Run(reserve, "ExecuteConfirm");
                    return Sentences.Finish(Said(ReserveLine(reserve), Construction()));
                },
                refusal: () => Number(reserve, "CurrentGivenAmount") > 0 ? null : ListNavigator.ArrowsChangeIt,
                marks: RowMarks.Scale,
                identity: "gold");
        }

        private string ReserveLine(object? reserve) => LabelValue.Join(Text(reserve, "ReserveText"), Amount(reserve, "CurrentReserveAmount"));

        /// <summary>
        /// The town's construction as its number on the screen says it, found by its kind. Read
        /// after a payment, it is the number the game made anew (the reserve's ExecuteConfirm
        /// has the screen do it, TownManagementVM.OnReserveUpdated, v1.5.7). Null where the
        /// screen shows none.
        /// </summary>
        private string? Construction()
        {
            object? construction = List(_town, "MiddleFirstTextList").Concat(List(_town, "MiddleSecondTextList"))
                .FirstOrDefault(stat => Number(stat, "Type") == ConstructionKind);
            if (construction == null)
            {
                Log.WarnOnce("The town management screen shows no number of construction: the answer after the gold says the reserve alone.");
                return null;
            }

            return NumberText(construction);
        }

        private string GoldLine(object? reserve) =>
            LabelValue.Join(
                Text(reserve, "AddGoldToReserveHint.HintText"),
                $"{Amount(reserve, "CurrentGivenAmount")} of {Amount(reserve, "MaxReserveAmount")}");

        /// <summary>
        /// A step of the gold: a hundred, a thousand with Shift, all or nothing with Ctrl. The
        /// slider's steps are hundreds, and its end is the most the player may give.
        /// </summary>
        private string StepGold(object? reserve, int direction)
        {
            int most = Math.Max(0, Number(reserve, "MaxReserveAmount"));
            int now = Math.Max(0, Math.Min(most, Number(reserve, "CurrentGivenAmount")));
            int size = Math.Abs(direction);
            int step = size >= 100 ? 1000 : 100;
            int wanted = size >= 1000
                ? (direction > 0 ? most : 0)
                : direction > 0 ? (now / 100 * 100) + step : ((now + 99) / 100 * 100) - step;
            Write(reserve, "CurrentGivenAmount", Math.Max(0, Math.Min(most, wanted)));
            return GoldLine(reserve);
        }

        private string Amount(object? target, string path) => Number(target, path).ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// A project's card: its name, its level (a picture on the card), and what the details
        /// panel says of its work. The card's bar shows how far it is built; the words say so
        /// where the game's text does not. At the highest level the game's number is not above
        /// 0: it divides by a cost of 0 there (BuildingHelper.GetProgressOfBuilding, v1.5.7).
        /// The row ends with the panel's explanation of what the project is for (round 154, the
        /// owner's word); the answers to the keys leave it out.
        /// </summary>
        private PanelRow ProjectRow(object project) => new PanelRow(
            () => Listed(ProjectLine(project), Text(project, "Explanation")),
            activateForResult: () =>
            {
                Run(project, "ExecuteAddRemoveToQueue");
                return ProjectLine(project);
            },
            refusal: () => AtTheTop(project),
            alternate: () => MakeActive(project, () => ProjectLine(project)),
            item: Details(() => Panel(project)),
            identity: project);

        private string ProjectLine(object project)
        {
            string work = Text(project, "ProductionText");
            string line = Listed(Text(project, "Name"), "level " + Number(project, "Level").ToString(CultureInfo.InvariantCulture), work);
            int progress = Number(project, "Progress");
            return progress > 0 && work.IndexOf('%') < 0
                ? $"{line} ({progress.ToString(CultureInfo.InvariantCulture)}%)"
                : line;
        }

        /// <summary>The game's words where a project's buttons do nothing, at the highest level (CanBuild, v1.5.7); null below it.</summary>
        private string? AtTheTop(object project) => Is(project, "CanBuild") ? null : Text(project, "AlreadyAtMaxText");

        /// <summary>
        /// The second action: the card's button that puts it at the head of the queue. The game
        /// greys it on the head itself, and its hover says why.
        /// </summary>
        private string MakeActive(object project, Func<string> after)
        {
            string? atTheTop = AtTheTop(project);
            if (atTheTop != null)
            {
                return atTheTop;
            }

            if (Number(project, "DevelopmentQueueIndex") == 0)
            {
                return Text(project, "SetAsActiveHint.HintText");
            }

            Run(project, "ExecuteSetAsActiveDevelopment");
            return after();
        }

        /// <summary>
        /// A daily project: its name, "selected" on the default, and last the panel's
        /// explanation of what it does (round 154, the owner's word), which Space's answer leaves out.
        /// </summary>
        private PanelRow DailyRow(object daily) => new PanelRow(
            () => Listed(DailyLine(daily), Text(daily, "Explanation")),
            activateForResult: () =>
            {
                Run(daily, "ExecuteSetAsActiveDevelopment");
                return DailyLine(daily);
            },
            item: Details(() => Panel(daily)),
            identity: daily);

        private string DailyLine(object daily) => Listed(Text(daily, "Name"), When(Is(daily, "IsDefault"), RowWords.Selected()));

        /// <summary>
        /// A project in the queue, in the queue's order. Space takes it out, as its small button
        /// does, which acts only below the highest level: there the row says the game's words,
        /// as the project's own row does (round 154; the console can raise a queued project).
        /// Left and Right move it one place, as a drag does: one later is a drop on its own place
        /// plus two, one earlier on its place minus one. At an end nothing moves.
        /// </summary>
        private PanelRow QueueRow(object project) => new PanelRow(
            () => QueueLine(project),
            adjust: direction => MoveInQueue(project, direction),
            activateForResult: () =>
            {
                string name = Text(project, "Name");
                Run(project, "ExecuteAddRemoveToQueue");
                return Is(project, "IsInQueue") ? QueueLine(project) : $"{name} removed from queue.";
            },
            refusal: () => AtTheTop(project),
            alternate: () => MakeActive(project, () => QueueLine(project)),
            item: Details(() => Panel(project)),
            identity: ("queue", project));

        private string QueueLine(object project) => Listed(Text(project, "Name"), Text(project, "ProductionText"));

        private string MoveInQueue(object project, int direction)
        {
            object? projects = Projects;
            int place = Number(project, "DevelopmentQueueIndex");
            int to = place + Math.Sign(direction);
            if (direction == 0 || to < 0 || to >= List(projects, "CurrentDevelopmentQueue").Count)
            {
                return QueueLine(project);
            }

            int drop = direction > 0 ? place + 2 : place - 1;
            ReflectionAccess.InvokeMethodWithArgs(projects, "ExecuteChangeQueueOrder", new object[] { project, drop, QueueTag }, Log);
            return QueueLine(project);
        }

        /// <summary>
        /// What the details panel shows of a project, in its order: the name, the work, the
        /// explanation, this level's effect and the next one's, and the cost. The game leaves
        /// the next level's effect empty for a daily project, which the panel hides. Null where
        /// it says nothing.
        /// </summary>
        private string? Panel(object? project)
        {
            if (project == null)
            {
                return null;
            }

            string panel = Said(
                Text(project, "Name"),
                Text(project, "ProductionText"),
                Text(project, "Explanation"),
                Text(project, "CurrentPositiveEffectText"),
                Text(project, "NextPositiveEffectText"),
                Text(project, "ProductionCostText"));
            return panel.Length == 0 ? null : panel;
        }
    }
}
