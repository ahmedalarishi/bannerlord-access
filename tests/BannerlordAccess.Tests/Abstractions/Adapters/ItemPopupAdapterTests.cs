using System;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Tests.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Abstractions.Adapters
{
    /// <summary>
    /// The reader of the small pictures on an item's card, held to the game (round 167). It cannot
    /// run offline: it has the game fill a card. The compiler checks what it calls. What it takes
    /// off the open screen by name are two private fields, and it finds the screen as what stands
    /// behind a hover. A change to one of them would leave every picture unsaid, and nothing in the
    /// build would say so.
    /// </summary>
    public sealed class ItemPopupAdapterTests : IDisposable
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private const string Inventory = "TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.";

        private readonly GameMetadata _game = new GameMetadata();

        public void Dispose() => _game.Dispose();

        private Type Screen => _game.Find(Inventory + "SPInventoryVM");

        [Fact]
        public void The_screen_holds_what_its_own_card_is_filled_with()
        {
            Type card = _game.Find(Inventory + "ItemMenuVM");
            Type usageFlags = Assert.Single(card.GetConstructors()).GetParameters().Single(part => part.Name == "getItemUsageSetFlags").ParameterType;
            Type character = card.GetMethod("SetItem")!.GetParameters().Single(part => part.Name == "character").ParameterType;

            Assert.Equal(usageFlags, Screen.GetField(ItemPopupAdapter.ScreensUsageFlags, Hidden)?.FieldType);
            Type? held = Screen.GetField(ItemPopupAdapter.ScreensCharacter, Hidden)?.FieldType;
            Assert.Equal("TaleWorlds.CampaignSystem.CharacterObject", held?.FullName);
            Assert.True(character.IsAssignableFrom(held));
        }

        /// <summary>A hover is a static function of the item's row. The screen puts a method of its own there, so the screen is the target.</summary>
        [Fact]
        public void The_screen_answers_a_hover_with_a_method_of_its_own()
        {
            Type item = _game.Find("TaleWorlds.Core.ViewModelCollection.ItemVM");

            FieldInfo? hover = item.GetField("ProcessItemTooltip", BindingFlags.Static | BindingFlags.Public);
            Assert.Equal(item, Assert.Single(hover!.FieldType.GetGenericArguments()));

            MethodInfo? answer = Screen.GetMethod("ProcessItemTooltip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.Equal(item, Assert.Single(answer!.GetParameters()).ParameterType);
        }
    }
}
