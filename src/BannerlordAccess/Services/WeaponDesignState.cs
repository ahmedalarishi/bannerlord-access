using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A weapon on the smithy's Forge tab as the screen shows it at one moment. Two of them,
    /// one from before a key and one from after it, give the line that says what the key
    /// changed (WeaponDesignLine). It holds texts and no object of the game's, because the
    /// game makes its rows anew at every change.
    /// </summary>
    public sealed class WeaponDesignState
    {
        /// <summary>"One Handed Sword".</summary>
        public string WeaponType { get; set; } = string.Empty;

        /// <summary>Which use of the weapon the numbers are for: "Two Handed".</summary>
        public string Usage { get; set; } = string.Empty;

        public List<DesignPiece> Pieces { get; } = new List<DesignPiece>();

        public List<DesignNumber> Numbers { get; } = new List<DesignNumber>();

        /// <summary>The words of the weapon's small pictures: "Civillian", "One Handed".</summary>
        public List<string> Flags { get; } = new List<string>();

        public DesignNumber? Difficulty { get; set; }

        /// <summary>The difficulty the client's order asks for; null without an order.</summary>
        public DesignNumber? OrderDifficulty { get; set; }

        /// <summary>The smith's skill, which the difficulty is compared with.</summary>
        public DesignNumber? Smithing { get; set; }

        /// <summary>The materials the weapon takes, as their rows read: "Crude Iron 12 (-2)".</summary>
        public List<string> Materials { get; } = new List<string>();

        /// <summary>The game's warning about an order: "Weapon should have Swing Cut Damage". Empty without one.</summary>
        public string Warning { get; set; } = string.Empty;

        /// <summary>The big button's word: "Forge".</summary>
        public string ForgeLabel { get; set; } = string.Empty;

        /// <summary>What is said of the big button while it is off: "Forge, disabled: " and the game's reason. Null while it is on.</summary>
        public string? ForgeOff { get; set; }
    }

    /// <summary>One piece of the weapon: the blade, the guard, the handle or the pommel.</summary>
    public sealed class DesignPiece
    {
        public DesignPiece(string kind, string id, string text, int? size = 100)
        {
            Kind = kind;
            Id = id;
            Text = text;
            Size = size;
        }

        /// <summary>"Blade".</summary>
        public string Kind { get; }

        /// <summary>Which piece it is. Two pieces can share a name.</summary>
        public string Id { get; }

        /// <summary>The piece in words: "Tournament Flat Blade, tier 1".</summary>
        public string Text { get; }

        /// <summary>In percent of the piece's normal size, 90 to 110. Null for an empty place, which has no slider.</summary>
        public int? Size { get; }
    }

    /// <summary>One number of the weapon, as the screen writes it.</summary>
    public sealed class DesignNumber
    {
        public DesignNumber(string label, string value, string? target = null, bool isMet = false)
        {
            Label = LabelValue.Tidy(label).TrimEnd(':');
            Value = value;
            Target = target;
            IsMet = isMet;
        }

        /// <summary>The game's label without its colon: "Swing Cut Damage".</summary>
        public string Label { get; }

        public string Value { get; }

        /// <summary>What the client of an order wants; null without one.</summary>
        public string? Target { get; }

        public bool IsMet { get; }

        /// <summary>A label and a value that the game wrote into one text: "Difficulty: 50". Null for an empty text.</summary>
        public static DesignNumber? Parse(string? text)
        {
            string tidy = LabelValue.Tidy(text);
            int colon = tidy.LastIndexOf(':');
            if (tidy.Length == 0)
            {
                return null;
            }

            return colon < 0
                ? new DesignNumber(tidy, string.Empty)
                : new DesignNumber(tidy.Substring(0, colon), tidy.Substring(colon + 1).Trim());
        }
    }
}
