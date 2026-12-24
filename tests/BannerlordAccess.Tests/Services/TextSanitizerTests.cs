using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class TextSanitizerTests
    {
        /// <summary>The coin's picture as the game puts it into its texts, its GOLD_ICON (read from the game's code, v1.5.7).</summary>
        private const string Coin = "<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">";

        /// <summary>The picture of influence, its INFLUENCE_ICON, by the same source.</summary>
        private const string Influence = "<img src=\"General\\Icons\\Influence@2x\" extend=\"5\">";

        [Fact]
        public void Sanitize_NullInput_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, TextSanitizer.Sanitize(null));
        }

        [Fact]
        public void Sanitize_PlainText_IsUnchanged()
        {
            Assert.Equal("Campaign", TextSanitizer.Sanitize("Campaign"));
        }

        [Fact]
        public void Sanitize_StripsRichTextTags()
        {
            // Bannerlord rich text uses HTML-like tags in some VM strings.
            Assert.Equal("Gold: 120", TextSanitizer.Sanitize("<span style=\"Gold\">Gold: 120</span>"));
        }

        [Fact]
        public void Sanitize_StripsImgTags_WithoutEatingSurroundingText()
        {
            Assert.Equal("120 denars", TextSanitizer.Sanitize("120 <img src=\"icon_gold\"/> denars"));
        }

        [Fact]
        public void Sanitize_KeyIconTags_SpeakTheKeyName()
        {
            // Tutorial hints and menus embed keycap icons; sighted players see a "W" picture.
            Assert.Equal(
                "Forwards with W",
                TextSanitizer.Sanitize("Forwards with <img src=\"General\\Keys\\W\" extend=\"2\">"));
        }

        [Fact]
        public void Sanitize_DropsMissingTextErrorPlaceholders()
        {
            // Troops without hand-written descriptions make GameTexts return its error
            // placeholder (field round 41: militia and conspiracy units); speaking a
            // developer error string is never information.
            Assert.Equal(
                string.Empty,
                TextSanitizer.Sanitize(
                    "ERROR: Text with id str_encyclopedia_unit_description doesn't exist! "
                    + "Variation: conspiracy_mounted_master_archer"));
        }

        [Fact]
        public void Sanitize_DropsErrorPlaceholders_EmbeddedInLongerText()
        {
            Assert.Equal(
                "Imperial Militia Veteran Archer. Up and down browse this page.",
                TextSanitizer.Sanitize(
                    "Imperial Militia Veteran Archer. ERROR: Text with id "
                    + "str_encyclopedia_unit_description doesn't exist! "
                    + "Variation: imperial_militia_veteran_archer. Up and down browse this page."));
        }

        [Fact]
        public void Sanitize_DropsErrorPlaceholders_WithoutAVariationSuffix()
        {
            Assert.Equal(
                string.Empty,
                TextSanitizer.Sanitize("ERROR: Text with id str_whatever doesn't exist!"));
        }

        [Fact]
        public void Sanitize_KeyIconTags_SplitCamelCaseNames()
        {
            Assert.Equal(
                "pan with Left Mouse Button",
                TextSanitizer.Sanitize("pan with <img src=\"General\\Keys\\LeftMouseButton\"/>"));
        }

        [Fact]
        public void Sanitize_KeyIconTags_UppercaseSingleLetters()
        {
            Assert.Equal(
                "Left with A",
                TextSanitizer.Sanitize("Left with <img src=\"General/Keys/a\">"));
        }

        [Fact]
        public void Sanitize_StripsUnresolvedLocalizationTokens()
        {
            // A TextObject that failed to resolve leaves its localization id in the raw string.
            Assert.Equal("Select Profile", TextSanitizer.Sanitize("{=wubDWOlh}Select Profile"));
        }

        [Fact]
        public void Sanitize_ReplacesEmDashWithComma_ScreenReadersAnnounceDash()
        {
            Assert.Equal("Sturgia, north", TextSanitizer.Sanitize("Sturgia — north"));
        }

        [Fact]
        public void Sanitize_ReplacesEnDashBetweenWordsWithComma()
        {
            Assert.Equal("Battania, west", TextSanitizer.Sanitize("Battania – west"));
        }

        [Fact]
        public void Sanitize_CollapsesWhitespaceRunsAndTrims()
        {
            Assert.Equal("New Campaign", TextSanitizer.Sanitize("  New \t  Campaign  "));
        }

        /// <summary>
        /// Some of the game's names end in a space, such as its perk "Mighty Blow " and its item
        /// "Simple Saber " (read from the game's code and files, v1.5.7), and the mod goes on
        /// behind a name with a comma: "Mighty Blow , at 275" was said on the character sheet.
        /// Chinese and Japanese have a wide comma of their own, which the mod's words use as well.
        /// </summary>
        [Theory]
        [InlineData("Mighty Blow , at 275", "Mighty Blow, at 275")]
        [InlineData("Simple Saber \u00A0, cost 50 , stock 2", "Simple Saber, cost 50, stock 2")]
        [InlineData("<b>Mighty Blow </b>, at 275", "Mighty Blow, at 275")]
        [InlineData("M\u00E4chtiger Schlag , bei 275", "M\u00E4chtiger Schlag, bei 275")]
        [InlineData("\u5F37\u529B\u306A\u4E00\u6483 \u3001275", "\u5F37\u529B\u306A\u4E00\u6483\u3001275")]
        [InlineData("\u53CC\u624B\u63E1\u67C4 \uFF0C\u5DF2\u9501\u5B9A", "\u53CC\u624B\u63E1\u67C4\uFF0C\u5DF2\u9501\u5B9A")]
        public void Sanitize_ASpaceBeforeAComma_IsTakenAway(string text, string spoken)
        {
            Assert.Equal(spoken, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// Before every other sign a space can be meant, counted in the game's texts, v1.5.7:
        /// French sets one before a question mark, an exclamation mark, a colon, a semicolon and a
        /// percent sign, German before three periods, and "Numpad ." is the name of a key. A screen
        /// reader names a period that stands alone, and that is all that tells of it, in a key's
        /// name as in a text the player typed.
        /// </summary>
        [Theory]
        [InlineData("En \u00EAtes-vous s\u00FBr ?")]
        [InlineData("Attention !")]
        [InlineData("Culture : 50 % ; Khuzait")]
        [InlineData("Und dann ...")]
        [InlineData("Numpad ., 2 of 40")]
        [InlineData("campaign.set_hero_trait Ira | Honor | 2 .")]
        public void Sanitize_ASpaceBeforeAnotherSign_Stays(string text)
        {
            Assert.Equal(text, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// Round 149, from a log: "by holding tab You can return at any time". The game ends a
        /// sentence by a new line and writes no period there.
        /// </summary>
        [Theory]
        [InlineData("You can leave by holding tab\nYou can return at any time.", "You can leave by holding tab. You can return at any time.")]
        [InlineData("<b>Ballista</b>\r\nShoots bolts.", "Ballista. Shoots bolts.")]
        [InlineData("Encumbrance\n \n  Total weight.", "Encumbrance. Total weight.")]
        [InlineData("Plains Battle\n- Cavalry gain a bonus\n- Archers gain none", "Plains Battle. - Cavalry gain a bonus. - Archers gain none")]
        [InlineData("The tax is increased by 3%\nProsperity decreases", "The tax is increased by 3%. Prosperity decreases")]
        [InlineData("The layout (categories and keys)\nDefault", "The layout (categories and keys). Default")]
        [InlineData("Grants 2 Jereeds\n+10% Ready Speed", "Grants 2 Jereeds. +10% Ready Speed")]
        public void Sanitize_ALineBreakAfterAWord_EndsTheSentence(string text, string spoken)
        {
            Assert.Equal(spoken, TextSanitizer.Sanitize(text));
        }

        [Theory]
        [InlineData("It is done.\nGo on.", "It is done. Go on.")]
        [InlineData("Is it done?\nGo on.", "Is it done? Go on.")]
        [InlineData("Choose:\nOne", "Choose: One")]
        [InlineData("One,\nTwo", "One, Two")]
        [InlineData("Wait\u2026\nGo on.", "Wait\u2026 Go on.")]
        [InlineData("\nIt is done\n", "It is done")]
        public void Sanitize_ALineBreakAfterAMarkOrAtTheEnd_AddsNothing(string text, string spoken)
        {
            Assert.Equal(spoken, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// Counted in the game's texts, v1.5.7: the next line begins with a small letter in 9 texts
        /// of five languages, and each goes on with the sentence. Japanese has no capitals to tell
        /// by, and breaks a line inside a sentence.
        /// </summary>
        [Theory]
        [InlineData("Murs\nniveau 2", "Murs niveau 2")]
        [InlineData("\u5012\u3057\u3066\n\u7AF6\u6280\u4F1A\u3067", "\u5012\u3057\u3066 \u7AF6\u6280\u4F1A\u3067")]
        public void Sanitize_ALineBreakInsideASentence_IsASpace(string text, string spoken)
        {
            Assert.Equal(spoken, TextSanitizer.Sanitize(text));
        }

        [Fact]
        public void Sanitize_TagOnlyInput_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, TextSanitizer.Sanitize("<img src=\"divider\"/>"));
        }

        /// <summary>
        /// The coin's picture inside a text of the game's is the game's own word for its money
        /// (round 152, the owner's answer): "Denars", its str_gold. The sentences are the game's
        /// own forms, read from the game's code, v1.5.7.
        /// </summary>
        [Theory]
        [InlineData("Earned: 5" + Coin, "Earned: 5 Denars")]
        [InlineData("Pay a 100" + Coin + " bribe to enter the castle.", "Pay a 100 Denars bribe to enter the castle.")]
        [InlineData("Yes, I have. (50" + Coin + ")", "Yes, I have. (50 Denars)")]
        [InlineData("This will cost you 300" + Coin + ".", "This will cost you 300 Denars.")]
        [InlineData("pay a 300 " + Coin + " daily tribute", "pay a 300 Denars daily tribute")]
        [InlineData("You don't have enough" + Coin + ".", "You don't have enough Denars.")]
        [InlineData(Coin, "Denars")]
        [InlineData("(" + Coin + "40)", "(Denars 40)")]
        [InlineData("40<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">", "40 Denars")]
        [InlineData("40<img src=\"General\\Icons\\Coin@2x\" extend=\"6\"/>", "40 Denars")]
        public void TheCoinsPicture_IsTheGamesWordForItsMoney(string text, string said)
        {
            Assert.Equal(said, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// Where the game's sentence says the word right after the picture, as
        /// "{AMOUNT}{GOLD_ICON} denars" does in 51 places of its code (read from the game's code,
        /// v1.5.7), the picture adds nothing: the word is not said twice. One word ending or two
        /// may differ, as "denar" from "Denars".
        /// </summary>
        [Theory]
        [InlineData("You will pay 500" + Coin + " denars.", "You will pay 500 denars.")]
        [InlineData("You don't have 500" + Coin + " Denars.", "You don't have 500 Denars.")]
        [InlineData("a purse full of 1" + Coin + " denar.", "a purse full of 1 denar.")]
        public void WhereTheGamesSentenceSaysTheWord_ThePictureAddsNothing(string text, string said)
        {
            Assert.Equal(said, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// The picture of influence inside a text of the game's is said as the game's word for it
        /// (round 158, the owner's answer): the number stood alone before. The sentences are the
        /// game's own forms, read from its code and its text files, v1.5.7.
        /// </summary>
        [Theory]
        [InlineData("You're going to spend 40" + Influence, "You're going to spend 40 Influence")]
        [InlineData("You're going to spend 40" + Influence + " to overrule the decision", "You're going to spend 40 Influence to overrule the decision")]
        [InlineData("You will lose 20" + Influence, "You will lose 20 Influence")]
        [InlineData("I want you to join my army. (40" + Influence + ")", "I want you to join my army. (40 Influence)")]
        [InlineData("This action costs 500" + Coin + " and 100" + Influence + ".", "This action costs 500 Denars and 100 Influence.")]
        [InlineData("You will pay 200" + Coin + ", 30" + Influence + ".", "You will pay 200 Denars, 30 Influence.")]
        [InlineData("+0.50" + Influence, "+0.50 Influence")]
        [InlineData("Each Influential supporter provides 0.10" + Influence + " per day.", "Each Influential supporter provides 0.10 Influence per day.")]
        public void ThePictureOfInfluence_IsTheGamesWordForIt(string text, string said)
        {
            Assert.Equal(said, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// The picture of morale, which the party screen has in what its changes do (round 164):
        /// the game's own word for it, its str_morale. Both forms are the game's, read from its
        /// text file, v1.5.7.
        /// </summary>
        [Theory]
        [InlineData("You will lose 3<img src=\"General\\Icons\\Morale@2x\" extend=\"4\">", "You will lose 3 Morale")]
        [InlineData("-0.5<img src=\"General\\Icons\\Morale@2x\" extend=\"4\">", "-0.5 Morale")]
        public void ThePictureOfMorale_IsTheGamesWordForIt(string text, string said)
        {
            Assert.Equal(said, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// The picture of a horse, which the party screen's list of upgrades has beside the number
        /// of horses they use (round 165). The word is the game's name for that kind of item, its
        /// str_item_category.horse, read from its text file, v1.5.7.
        /// </summary>
        [Fact]
        public void ThePictureOfAHorse_IsTheGamesWordForIt()
        {
            Assert.Equal("-2 Mount", TextSanitizer.Sanitize("-2<img src=\"StdAssets\\ItemIcons\\Mount\" extend=\"14\">"));
        }

        /// <summary>Two of the game's sentences name influence before the number: the word is not said twice.</summary>
        [Theory]
        [InlineData("You don't have enough influence for this solution. (30" + Influence + ")", "You don't have enough influence for this solution. (30)")]
        [InlineData("Influence Gained: + 5 " + Influence, "Influence Gained: + 5")]
        [InlineData("You get 5" + Influence + " influence.", "You get 5 influence.")]
        [InlineData("Influence Gained: <b>+ 5</b>" + Influence, "Influence Gained: + 5")]
        public void WhereTheGamesSentenceNamesInfluenceItself_ThePictureAddsNothing(string text, string said)
        {
            Assert.Equal(said, TextSanitizer.Sanitize(text));
        }

        /// <summary>
        /// Many a line is put together from several texts of the screen's. A word that has a
        /// number of its own already names that one, and not the next.
        /// </summary>
        [Fact]
        public void AnotherNumberOfInfluenceBefore_DoesNotSilenceThePicture()
        {
            Assert.Equal(
                "Total Influence: 993. Your fine: 40 Influence",
                TextSanitizer.Sanitize("Total Influence: 993. Your fine: 40" + Influence));
        }

        /// <summary>The coin keeps the rule the owner gave it in round 152: only the word right after it silences it.</summary>
        [Fact]
        public void TheCoin_IsSaidAlsoWhereItsWordCameBeforeTheNumber()
        {
            Assert.Equal("Your fine in denars: 500 Denars", TextSanitizer.Sanitize("Your fine in denars: 500" + Coin));
        }

        [Fact]
        public void AnotherPictureOfTheGames_StillSaysNothing()
        {
            Assert.Equal("40", TextSanitizer.Sanitize("40<img src=\"General\\Icons\\issue_target_icon\" extend=\"4\">"));
        }
    }
}
