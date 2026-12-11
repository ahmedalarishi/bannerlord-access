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
    /// The smithy's side of the game as the game's own calls give it (round 139, step 8 of
    /// docs/PLAN-2026-12.md). A piece's hint and a weapon's stats come from the game's tooltip
    /// generator, through <see cref="ItemStatsAdapter"/>, which the trade's popup shares.
    ///
    /// A crafted weapon's name is asked in the game's usual text dialog, with the game's own
    /// rule for such names (round 122). The smithy has a text field for it, but over that
    /// field the mod's keys and the game's would act on the letters as well. The dialog begins
    /// with an empty field, as the game's own dialogs for a name do.
    /// </summary>
    internal sealed class SmithyGameAdapter : ISmithyGame
    {
        private readonly LogService _log;

        internal SmithyGameAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public string? PieceStats(object? pieceCard) => ItemStatsAdapter.ReadPieceStats(pieceCard, _log);

        public string? WeaponStats(object weaponRow) => ItemStatsAdapter.ReadSmeltingItemStats(weaponRow, _log);

        /// <param name="title">A text of the game's, with its id.</param>
        public void AskName(string title, Action<string> named)
        {
            ReflectionAccess.Guard(_log, "item name dialog", false, () =>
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
