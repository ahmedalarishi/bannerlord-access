namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Some of the game's own texts in Japanese and in Chinese, as its language files write
    /// them (v1.5.7), each named for the English it translates (round 132). They end a
    /// sentence in a full stop of their own and write the other marks wide; each text here
    /// stops before its last mark, which a test puts after it, as the game does.
    /// </summary>
    internal static class GameSentences
    {
        /// <summary>The game's full stop in Japanese and Chinese, U+3002.</summary>
        public const string FullStop = "\u3002";

        /// <summary>The wide exclamation mark.</summary>
        public const string ExclamationMark = "\uFF01";

        /// <summary>The wide question mark.</summary>
        public const string QuestionMark = "\uFF1F";

        /// <summary>The wide colon.</summary>
        public const string Colon = "\uFF1A";

        /// <summary>"No saved games found", in simplified Chinese; the game ends it in a full stop.</summary>
        public const string NoSavedGames = "\u672A\u627E\u5230\u5B58\u6863";

        /// <summary>"Saved Games", the main menu's row, in simplified Chinese.</summary>
        public const string SavedGames = "\u8F7D\u5165\u6E38\u620F";

        /// <summary>"Weapon Crafted", in Japanese; the game ends it in an exclamation mark.</summary>
        public const string WeaponCrafted = "\u6B66\u5668\u3092\u4F5C\u6210\u3057\u305F";

        /// <summary>"Who are you? What do you want", in Japanese; the game ends it in a question mark.</summary>
        public const string WhoAreYou = "\u541B\u306F\u8AB0\u3060\uFF1F\u4F55\u304B\u7528\u304B";

        /// <summary>"Hand over your goods, or die", in simplified Chinese; the game ends it in an exclamation mark.</summary>
        public const string HandOverYourGoods = "\u4EA4\u51FA\u4F60\u7684\u8D27\u7269\uFF0C\u4E0D\u7136\u5C31\u53BB\u6B7B";

        /// <summary>"Just hand over the money to make the problem go away", a map incident's option, in Japanese; the game ends it in a full stop.</summary>
        public const string HandOverTheMoney = "\u5384\u4ECB\u4E8B\u3092\u907F\u3051\u308B\u305F\u3081\u3001\u3055\u3063\u3055\u3068\u304A\u91D1\u3092\u6E21\u3059";

        /// <summary>"The following heroes can craft this weapon", in simplified Chinese; the game ends it in a colon.</summary>
        public const string TheseHeroesCanCraftIt = "\u4EE5\u4E0B\u82F1\u96C4\u53EF\u953B\u9020\u8BE5\u6B66\u5668";

        /// <summary>
        /// "You are not strong enough to attack. Recruit more troops from the village", in
        /// Japanese: two sentences, the first with its full stop; the game ends the second in one too.
        /// </summary>
        public const string NotStrongEnough =
            "\u653B\u6483\u3092\u4ED5\u639B\u3051\u308B\u306B\u306F\u6226\u529B\u304C\u4F4E\u3059\u304E\u307E\u3059\u3002"
            + "\u6751\u304B\u3089\u3082\u3063\u3068\u5175\u3092\u96C7\u3044\u307E\u3057\u3087\u3046";

        /// <summary>
        /// "On the 3rd day of Spring, 1084, you found the artifact which Tacteos mentioned", a
        /// notice of the story, in Japanese: the date a sentence of its own with its full stop;
        /// the game ends the second sentence in one too.
        /// </summary>
        public const string FoundTheArtifact =
            "1084\u5E74\u3001\u6625\u30FB3\u65E5\u76EE\u3002"
            + "\u3042\u306A\u305F\u306F\u3001\u30BF\u30AF\u30C6\u30AA\u30B9\u304C\u8A00\u3063\u3066\u3044\u305F\u907A\u7269\u3092\u767A\u898B\u3057\u307E\u3057\u305F";

        /// <summary>"Gain 20 renown", an outcome of a map incident, in Japanese; the game writes no mark after it.</summary>
        public const string GainRenown = "\u540D\u58F0\u3092" + "20" + "\u7372\u5F97\u3059\u308B";

        /// <summary>"Caladog", in simplified Chinese.</summary>
        public const string Caladog = "\u5361\u62C9\u591A\u683C";

        /// <summary>"Sargot", in simplified Chinese.</summary>
        public const string Sargot = "\u8428\u54E5\u7279";

        /// <summary>
        /// "+2 relation chance with notables per day", a line of a card of a clan member to send,
        /// in simplified Chinese; the game ends it in a full stop.
        /// </summary>
        public const string RelationChanceWithNotables = "+2 \u6BCF\u5929\u4E0E\u8981\u4EBA\u7684\u5173\u7CFB\u51E0\u7387";

        /// <summary>
        /// "No relevant perks/effects", a card's property with a title alone, in simplified
        /// Chinese; the game writes no mark after it.
        /// </summary>
        public const string NoRelevantPerks = "\u65E0\u76F8\u5173\u7279\u957F/\u6548\u679C";

        /// <summary>"New owner of Sargot is Caladog", a line of a war's log, in simplified Chinese; the game ends it in a full stop.</summary>
        public const string NewOwnerOfSargot = Sargot + "\u7684\u65B0\u4EFB\u9886\u4E3B\u662F" + Caladog;

        /// <summary>"Summer 3, 1085", the date of a line of a war's log, in simplified Chinese.</summary>
        public const string Summer3 = "1085\u5E74\u590F\u5B63" + "3\u65E5";

        /// <summary>"Caladog's Party", in simplified Chinese.</summary>
        public const string CaladogsParty = Caladog + "\u7684\u90E8\u961F";

        /// <summary>"Defending Sargot", what a party is doing, in simplified Chinese; the game ends it in a full stop.</summary>
        public const string DefendingSargot = "\u6B63\u5728\u9632\u5B88" + Sargot;

        /// <summary>"Food", the label of a party's food, in simplified Chinese.</summary>
        public const string Food = "\u98DF\u7269";

        /// <summary>"Speed", the label of a party's speed, in simplified Chinese.</summary>
        public const string Speed = "\u901F\u5EA6";

        /// <summary>"View Distance", the label of how far a party sees, in simplified Chinese.</summary>
        public const string ViewDistance = "\u89C6\u8DDD";

        /// <summary>"You have encountered Looters", an encounter's menu, in Japanese; the game ends it in a full stop.</summary>
        public const string EncounteredLooters = "\u7565\u596A\u8005\u3068\u906D\u9047\u3057\u307E\u3057\u305F";

        /// <summary>"Movement", the title of a page of the board game's rules, in simplified Chinese; the game writes no mark after it.</summary>
        public const string Movement = "\u79FB\u52A8";

        /// <summary>
        /// "You can only move a pawn that has an opposing pawn next to it, to the center tile",
        /// the first sentence of that page, in simplified Chinese; the game ends it in a full stop.
        /// </summary>
        public const string OnlyToTheCenter = "\u4F60\u53EA\u80FD\u5C06\u65C1\u8FB9\u6709\u5BF9\u65B9\u68CB\u5B50\u7684\u68CB\u5B50\u79FB\u52A8\u5230\u4E2D\u5FC3\u683C";

        /// <summary>"Smithing Difficulty", the title of a tooltip of the smithy, in simplified Chinese.</summary>
        public const string SmithingDifficulty = "\u953B\u9020\u96BE\u5EA6";

        /// <summary>
        /// "Determines how difficult the design is to forge. Difficulties lower than the Smithing
        /// skill...", the text of that tooltip, in simplified Chinese: two sentences, the first
        /// with its full stop, the second with wide commas and a wide semicolon inside; the game
        /// ends it in a full stop.
        /// </summary>
        public const string HowDifficultToForge =
            "\u51B3\u5B9A\u4E86\u8BE5\u914D\u65B9\u953B\u9020\u7684\u96BE\u5EA6\u3002"
            + "\u914D\u65B9\u96BE\u5EA6\u4F4E\u4E8E\u953B\u9020\u6280\u80FD\u65F6\uFF0C\u81F3\u5C11\u80FD\u4EA7\u51FA\u5408\u683C\u7684\u7269\u54C1\uFF1B"
            + "\u914D\u65B9\u96BE\u5EA6\u9AD8\u4E8E\u953B\u9020\u6280\u80FD\u65F6\uFF0C\u5219\u4F1A\u6D88\u8017\u66F4\u591A\u4F53\u529B\uFF0C"
            + "\u5E76\u53EF\u80FD\u4EA7\u51FA\u8D28\u91CF\u4E0D\u4F73\u7684\u7269\u54C1";

        /// <summary>"Bodkin Arrows", in Japanese.</summary>
        public const string BodkinArrows = "\u30DC\u30C9\u30AD\u30F3\u306E\u77E2";

        /// <summary>"Quiver is empty", the game's reason why F does nothing, in Japanese; the game ends it in a full stop.</summary>
        public const string QuiverIsEmpty = "\u77E2\u7B52\u304C\u7A7A\u3067\u3059";

        /// <summary>"Workshop gains 10% of its revenue", an outcome of a map incident, in simplified Chinese; the game ends it in a full stop.</summary>
        public const string WorkshopGainsRevenue = "\u5DE5\u574A\u83B7\u5F97" + "10%" + "\u7684\u7A0E\u6536";

        /// <summary>"Lose 5 hit points", an outcome of a map incident, in simplified Chinese; the game writes no mark after it.</summary>
        public const string LoseHitPoints = "\u635F\u5931" + "5" + "\u751F\u547D\u503C";

        /// <summary>"Can sell at Sargot for: 120", a trade rumor, in Japanese; the game ends it in a full stop.</summary>
        public const string CanSellAtSargot = "\u30B5\u30FC\u30B4\u30C3\u30C8\u306B\u3066" + "120" + "\u3067\u58F2\u5374\u53EF\u80FD";

        /// <summary>"Can buy at Sargot for: 80", a trade rumor, in Japanese; the game writes no mark after it.</summary>
        public const string CanBuyAtSargot = "\u30B5\u30FC\u30B4\u30C3\u30C8\u306B\u3066" + "80" + "\u3067\u8CFC\u5165\u53EF\u80FD";

        /// <summary>"You have collected enough information", an entry of a quest's log, in Japanese; the game ends it in a full stop.</summary>
        public const string CollectedEnoughInformation = "\u5341\u5206\u306A\u60C5\u5831\u304C\u96C6\u307E\u308A\u307E\u3057\u305F";

        /// <summary>"Collected Tools", the name of a task of a quest's log, in Japanese.</summary>
        public const string CollectedTools = "\u5DE5\u5177\u3092\u53CE\u96C6\u3057\u305F";

        /// <summary>"Forge", the smithy's big button, in simplified Chinese.</summary>
        public const string Forge = "\u953B\u9020";

        /// <summary>"You haven't unlocked some of the selected pieces", why the smithy cannot forge, in simplified Chinese; the game ends it in a full stop.</summary>
        public const string PiecesLocked = "\u90E8\u5206\u5DF2\u9009\u90E8\u4EF6\u672A\u89E3\u9501";

        /// <summary>"You don't have all required materials", why the smithy cannot forge, in simplified Chinese; the game ends it in an exclamation mark.</summary>
        public const string MaterialsMissing = "\u4F60\u7F3A\u4E4F\u6240\u9700\u6750\u6599";

        /// <summary>"One of the following happens", over the branches of a map incident's outcome, in simplified Chinese; the game ends it in a colon.</summary>
        public const string OneOfTheFollowingHappens = "\u53D1\u751F\u4EE5\u4E0B\u60C5\u51B5\u4E4B\u4E00";

        /// <summary>"Nothing happens", an outcome of a map incident, in simplified Chinese.</summary>
        public const string NothingHappens = "\u65E0\u4E8B\u53D1\u751F";

        /// <summary>"Can't Reload on Horseback", a small picture of a crossbow's card, in Japanese; the game ends it in a full stop.</summary>
        public const string CantReloadOnHorseback = "\u9A0E\u4E57\u4E2D\u306B\u518D\u88C5\u586B\u306F\u3067\u304D\u307E\u305B\u3093";
    }
}
