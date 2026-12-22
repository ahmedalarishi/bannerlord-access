using BannerlordAccess.Abstractions;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 158: which type a party is of, for the rows of the options screen about parties in
    /// sight. It is of one type only, and an enemy is an enemy before all else.
    /// </summary>
    public class MapPartyTests
    {
        [Theory]
        [InlineData(false, true, false, false, PartyType.LordOrArmy)]
        [InlineData(false, false, true, false, PartyType.Caravan)]
        [InlineData(false, false, false, true, PartyType.Villagers)]
        [InlineData(false, false, false, false, PartyType.Other)]
        [InlineData(true, true, false, false, PartyType.Enemy)]
        [InlineData(true, false, true, false, PartyType.Enemy)]
        [InlineData(true, false, false, true, PartyType.Enemy)]
        [InlineData(true, false, false, false, PartyType.Enemy)]
        public void APartyIsOfOneType(bool isEnemy, bool isLords, bool isCaravan, bool isVillagers, PartyType expected)
        {
            Assert.Equal(expected, MapParty.TypeOf(isEnemy, isLords, isCaravan, isVillagers));
        }
    }
}
