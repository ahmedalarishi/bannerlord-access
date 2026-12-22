using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using Helpers;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The game's dialog for a name, as the game's own calls give it (round 150). It is the
    /// dialog the game asks a new name with on its clan screen (ClanLordItemVM.ExecuteRename,
    /// read from the game's code, v1.5.7): Done and Cancel in the game's words, and the game's
    /// own rule for that kind of name, which keeps Done grey and gives the reason as the name
    /// is typed. A screen's own text field would hear the mod's keys as well; the dialog takes
    /// the keyboard for itself. The smithy's weapon begins empty (round 139); a name in
    /// character creation begins as it stands. An amount begins empty too, and is held to a
    /// rule of the mod's (round 158): the game's own dialogs of this kind ask for names alone.
    /// </summary>
    internal sealed class NameDialogAdapter : INameDialog
    {
        private readonly LogService _log;

        internal NameDialogAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <param name="title">A text of the game's, with or without its id.</param>
        public void Ask(NameKind kind, string title, string startsWith, Action<string> named)
        {
            ReflectionAccess.Guard(_log, "name dialog", false, () =>
            {
                InformationManager.ShowTextInquiry(new TextInquiryData(
                    new TextObject(title).ToString(),
                    string.Empty,
                    isAffirmativeOptionShown: true,
                    isNegativeOptionShown: true,
                    GameTexts.FindText("str_done").ToString(),
                    GameTexts.FindText("str_cancel").ToString(),
                    named,
                    negativeAction: null,
                    shouldInputBeObfuscated: false,
                    textCondition: RuleFor(kind),
                    soundEventPath: string.Empty,
                    defaultInputText: startsWith));
                return true;
            });
        }

        private static Func<string, Tuple<bool, string>> RuleFor(NameKind kind) => kind switch
        {
            NameKind.Hero => CampaignUIHelper.IsStringApplicableForHeroName,
            NameKind.Clan => FactionHelper.IsClanNameApplicable,
            NameKind.Amount => AmountRule,
            _ => ItemRule,
        };

        private static Tuple<bool, string> ItemRule(string name)
        {
            Tuple<bool, TextObject> answer = CampaignUIHelper.IsStringApplicableForItemName(name);
            return Tuple.Create(answer.Item1, answer.Item2.ToString());
        }

        private static Tuple<bool, string> AmountRule(string typed)
        {
            string? refusal = TypedAmount.Refusal(typed);
            return Tuple.Create(refusal == null, refusal ?? string.Empty);
        }
    }
}
