using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>The end of a campaign: what ended it, and the statistics of all of it.</summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The statistics as the screen shows them (GameOverVM and its prefab GameOverScreen, read
        /// from the game's code and files, v1.5.7). The five categories are pictures to click, with
        /// no word on them or under the mouse, and the chosen one's name stands over its numbers:
        /// one selector here, by the title that stands over all of it. The game opens with the
        /// first one chosen, and always has one. Then the numbers of the chosen one, a row each,
        /// and the screen's one button by its own text. The small picture beside some numbers, such
        /// as a coin, adds no word: what is counted is in the number's name.
        /// </summary>
        internal static ListSource CreateCampaignEndSource(object viewModel, LogService log)
        {
            List<object> Categories() => ReflectionAccess.ReadList(viewModel, "Categories", log);

            return PanelRow.ToSource(() =>
            {
                var rows = new List<PanelRow>();
                new ListSelector(
                    () => PanelText(viewModel, "StatisticsTitle", log),
                    () => string.Empty,
                    log,
                    new ListSelector.Part(
                        Categories,
                        category => PanelText(category, "Name", log),
                        choose: category => ReflectionAccess.InvokeParameterlessMethod(category, "ExecuteSelectCategory", log)))
                    .AddTo(rows);
                object? chosen = Categories().Find(category => ReflectionAccess.ReadProperty<bool>(category, "IsSelected", log));
                if (chosen != null)
                {
                    foreach (object number in ReflectionAccess.ReadList(chosen, "Items", log))
                    {
                        rows.Add(InfoRow(() => SpokenCount.AsList(LabelValue.Join(
                            PanelText(number, "DefinitionText", log), PanelText(number, "ValueText", log)))));
                    }
                }

                rows.Add(new PanelRow(
                    text: () => PanelText(viewModel, "CloseText", log),
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteClose", log)));
                return rows;
            });
        }

        /// <summary>The screen at the end of a campaign.</summary>
        private static void RegisterCampaignEnd(ScreenDescriptorRegistry registry)
        {
            // Movie 'GameOverScreen' on a screen of its own (GauntletGameOverScreen, read from the
            // game's code, v1.5.7). It comes when the player has retired, when the clan is no more,
            // and after the victory of the main story. Escape is the one key it reads, as the key
            // comes up, and does what its button does: to the main menu, and after a victory back
            // to the map. Enter is free: the event log takes it on the main menu, on the map and in
            // a scene alone. So it presses the row here, as Space does.
            registry.Register(
                "SandBox.ViewModelCollection.GameOver.GameOverVM",
                new ScreenDescriptor("End of the campaign")
                {
                    // The screen's title says what it is, as in "You have retired."; the name
                    // above is for the log.
                    AnnounceProperties = new[] { "TitleText", "StatisticsTitle" },
                    ScreenNameSpeech = ScreenNameSpeech.Never,
                    DynamicAttachHint = (viewModel, log) =>
                        "Up and down browse; Left and Right on the first row change the category. "
                        + LabelValue.Join("Escape leaves", PanelText(viewModel, "CloseText", log)) + ".",
                    CustomListSource = CreateCampaignEndSource,
                });
        }
    }
}
