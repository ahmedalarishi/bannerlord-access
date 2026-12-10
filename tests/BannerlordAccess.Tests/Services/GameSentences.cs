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
    }
}
