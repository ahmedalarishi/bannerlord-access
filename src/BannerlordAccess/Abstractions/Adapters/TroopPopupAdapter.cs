using System;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// A troop's popup as the game's own calls give it (round 164): the rows of the game's refresher
    /// for a troop, TooltipRefresherCollection.RefreshCharacterTooltip, and the game's sentence on a
    /// volunteer whose notable likes the player too little, as the volunteer's card writes it
    /// (RecruitVolunteerTroopVM.ExecuteBeginHint). Both read from the game's code, v1.5.7.
    /// </summary>
    internal sealed class TroopPopupAdapter : ITroopPopup
    {
        private readonly LogService _log;

        internal TroopPopupAdapter(LogService log)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        /// <summary>Without the title: it is the troop's name, which the row has said.</summary>
        public string? Stats(object? troop) => ReflectionAccess.Guard<string?>(_log, "troop popup read", null, () =>
            troop is CharacterObject character
                ? Sentences.Join(TooltipReader.Lines(
                    ItemStatsAdapter.Rows(TooltipRefresherCollection.RefreshCharacterTooltip, character), _log, withoutTitle: true))
                : null);

        public string? TooLittleRelation(int have, int need) => ReflectionAccess.Guard<string?>(_log, "relation sentence read", null, () =>
        {
            TextObject sentence = GameTexts.FindText("str_recruit_volunteers_not_enough_relation");
            sentence.SetTextVariable("newline", "\n");
            sentence.SetTextVariable("REL1", have);
            sentence.SetTextVariable("REL2", need);
            return sentence.ToString();
        });
    }
}
