using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// Asks for a crafted weapon's name in the game's usual text dialog, with the game's own
    /// rule for such names (round 122). The smithy has a text field for it, but over that
    /// field the mod's keys and the game's would act on the letters as well. The dialog begins
    /// with an empty field, as the game's own dialogs for a name do.
    /// </summary>
    internal static class ItemNameDialogAdapter
    {
        /// <param name="title">A text of the game's, with its id.</param>
        internal static void Ask(string title, Action<string> named, LogService log)
        {
            ReflectionAccess.Guard(log, "item name dialog", false, () =>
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
                    textCondition: Check));
                return true;
            });
        }

        private static Tuple<bool, string> Check(string name)
        {
            Tuple<bool, TextObject> answer = CampaignUIHelper.IsStringApplicableForItemName(name);
            return Tuple.Create(answer.Item1, answer.Item2.ToString());
        }
    }
}
