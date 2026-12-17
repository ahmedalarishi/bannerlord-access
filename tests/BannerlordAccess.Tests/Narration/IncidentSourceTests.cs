using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The traveling-event popup against v1.5.7 (MapIncidentVM with fakes of the game's
    /// member names): an option's Hint is now a MapIncidentHintVM tree, not a string, so
    /// the row reads the option, its selection, then the outcome tree in the panel's
    /// order. Space selects; Enter stays the game's confirm.
    /// </summary>
    public class IncidentSourceTests : ScreenBuilderTests
    {
        [StandsFor("SandBox.ViewModelCollection.Map.Incidents.MapIncidentHintVM")]
        private sealed class FakeIncidentHint
        {
            public FakeIncidentHint(string? text, string? chance = null, params FakeIncidentHint[] children)
            {
                Text = text;
                ChanceText = chance;
                ChildHints.AddRange(children);
            }

            public string? Text { get; }

            public string? ChanceText { get; }

            public List<FakeIncidentHint> ChildHints { get; } = new List<FakeIncidentHint>();
        }

        [StandsFor("SandBox.ViewModelCollection.Map.Incidents.MapIncidentOptionVM")]
        private sealed class FakeIncidentOption
        {
            public string Description { get; set; } = string.Empty;

            public bool IsSelected { get; set; }

            public FakeIncidentHint? Hint { get; set; }

            public void ExecuteSelect() => IsSelected = true;
        }

        [StandsFor("SandBox.ViewModelCollection.Map.Incidents.MapIncidentVM")]
        private sealed class FakeIncident
        {
            public string Title => "The sick traveler";

            public string Description => "A traveler asks you for help.";

            public List<FakeIncidentOption> Options { get; } = new List<FakeIncidentOption>();

            /// <summary>Whether an option is chosen.</summary>
            public bool CanConfirm { get; set; }

            public string ConfirmText => "Done";

            public FakeHint ConfirmHint { get; } = new FakeHint("You must select an option");
        }

        /// <summary>
        /// Round 147: before an option is chosen the game's Enter does nothing, and only the
        /// button's tooltip says why (GauntletMapIncidentView and MapIncidentVM, read from the
        /// game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void WithNoOptionChosen_EnterSaysTheGamesReason()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            var incident = new FakeIncident();
            var play = new ScreenInPlay(
                registry.Find("SandBox.ViewModelCollection.Map.Incidents.MapIncidentVM")!, incident, Log);

            Assert.Equal(new[] { "You must select an option" }, play.SaidAtEnter());

            incident.CanConfirm = true;
            Assert.Empty(play.SaidAtEnter());
        }

        [Fact]
        public void OptionsReadTheirOutcomeTree_AndSpaceSelects()
        {
            var incident = new FakeIncident();
            var pay = new FakeIncidentOption
            {
                Description = "Pay them 100 denars.",
                Hint = new FakeIncidentHint(null, null,
                    new FakeIncidentHint("• Lose 100 denars"),
                    new FakeIncidentHint("• Gain 1 Mercy")),
            };
            var refuse = new FakeIncidentOption
            {
                Description = "Refuse",
                Hint = new FakeIncidentHint(null, null,
                    new FakeIncidentHint("• One of the following happens:", null,
                        new FakeIncidentHint(null, "70%", new FakeIncidentHint("• Nothing happens")),
                        new FakeIncidentHint(null, "30%", new FakeIncidentHint("• Lose 5 health")))),
            };
            var silent = new FakeIncidentOption { Description = "Walk away" };
            incident.Options.Add(pay);
            incident.Options.Add(refuse);
            incident.Options.Add(silent);

            ListSource source = KnownScreens.CreateIncidentSource(incident, Log)!;

            Assert.Equal(3, source.Count());
            Assert.Equal("Pay them 100 denars. Lose 100 denars. Gain 1 Mercy", source.TextAt(0));
            Assert.Equal(
                "Refuse. One of the following happens: 70%: Nothing happens, 30%: Lose 5 health",
                source.TextAt(1));
            Assert.Equal("Walk away", source.TextAt(2));

            new ListNavigator(source).Activate(1);

            Assert.True(refuse.IsSelected);
            Assert.Equal(
                "Refuse, selected. One of the following happens: 70%: Nothing happens, 30%: Lose 5 health",
                source.TextAt(1));
        }

        /// <summary>
        /// Round 132: the game's Japanese ends an option in its own full stop, which goes as a
        /// period does before the selection and the outcomes.
        /// </summary>
        [Fact]
        public void AnOptionInJapanese_LosesTheGamesOwnFullStop()
        {
            var incident = new FakeIncident();
            var pay = new FakeIncidentOption
            {
                Description = HandOverTheMoney + FullStop,
                Hint = new FakeIncidentHint(null, null, new FakeIncidentHint("• " + GainRenown)),
            };
            incident.Options.Add(pay);

            ListSource source = KnownScreens.CreateIncidentSource(incident, Log)!;

            Assert.Equal(HandOverTheMoney + ". " + GainRenown, source.TextAt(0));
            new ListNavigator(source).Activate(0);
            Assert.Equal(HandOverTheMoney + ", selected. " + GainRenown, source.TextAt(0));
        }
    }
}
