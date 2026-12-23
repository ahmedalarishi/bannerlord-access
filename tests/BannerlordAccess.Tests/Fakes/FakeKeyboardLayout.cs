using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The layout of a keyboard as Windows' own tables have it (round 164): for each row of the
    /// keyboard what its keys write alone, with Shift and with AltGr. The rows were read out of
    /// Windows' layout libraries, such as KBDGR.DLL for German, by a script and not typed. A space
    /// stands for a key that writes nothing there, or more than one character.
    /// </summary>
    internal sealed class FakeKeyboardLayout : IKeyboardLayout
    {
        /// <summary>The keys of the four rows, from the key above Tab to the one before the right Shift.</summary>
        private static readonly Key[][] Rows =
        {
            new[] { Key.Tilde, Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9, Key.D0, Key.Minus, Key.EqualsSign },
            new[] { Key.Q, Key.W, Key.E, Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P, Key.OpenBraces, Key.CloseBraces },
            new[] { Key.A, Key.S, Key.D, Key.F, Key.G, Key.H, Key.J, Key.K, Key.L, Key.SemiColon, Key.Apostrophe },
            new[] { Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N, Key.M, Key.Comma, Key.Period, Key.Slash },
        };

        private readonly Dictionary<Key, (char? Alone, char? WithShift, char? WithAltGr)> _written = new Dictionary<Key, (char?, char?, char?)>();

        /// <param name="written">For each of the four rows what its keys write alone, with Shift and with AltGr; last the numpad's decimal key.</param>
        private FakeKeyboardLayout(params string[] written)
        {
            for (int row = 0; row < Rows.Length; row++)
            {
                for (int place = 0; place < Rows[row].Length; place++)
                {
                    _written[Rows[row][place]] = (At(written[row * 3], place), At(written[(row * 3) + 1], place), At(written[(row * 3) + 2], place));
                }
            }

            _written[Key.NumpadPeriod] = (At(written[Rows.Length * 3], 0), null, null);
        }

        /// <summary>Every key that writes something, in the order of the rows, and last the numpad's decimal key.</summary>
        internal static IReadOnlyList<Key> KeysThatWrite { get; } = Rows.SelectMany(row => row).Concat(new[] { Key.NumpadPeriod }).ToArray();

        /// <summary>The layouts by name, for the cases of a theory.</summary>
        internal static IReadOnlyDictionary<string, Func<FakeKeyboardLayout>> ByName { get; } = new Dictionary<string, Func<FakeKeyboardLayout>>
        {
            ["US"] = Us,
            ["UK"] = Uk,
            ["US International"] = UsInternational,
            ["German"] = German,
            ["Swiss German"] = SwissGerman,
            ["French"] = French,
            ["Italian"] = Italian,
            ["Spanish"] = Spanish,
            ["Brazilian"] = Brazilian,
            ["Turkish"] = Turkish,
            ["Hungarian"] = Hungarian,
            ["Lithuanian"] = Lithuanian,
            ["Japanese"] = Japanese,
            ["Dvorak"] = Dvorak,
            ["Russian"] = Russian,
            ["Greek"] = Greek,
            ["Arabic"] = Arabic,
        };

        /// <summary>The keys whose accent waits for the next letter where nothing is held.</summary>
        internal HashSet<Key> Dead { get; private set; } = new HashSet<Key>();

        /// <summary>The keys the layout was asked for, in order.</summary>
        internal List<Key> Asked { get; } = new List<Key>();

        /// <summary>Whether Windows has no answer.</summary>
        internal bool Fails { get; set; }

        public bool TryRead(Key key, out KeyWriting writing)
        {
            Asked.Add(key);
            bool known = _written.TryGetValue(key, out (char? Alone, char? WithShift, char? WithAltGr) written) && !Fails;
            writing = known ? new KeyWriting(written.Alone, Dead.Contains(key), written.WithShift, written.WithAltGr) : default;
            return known;
        }

        /// <summary>The same layout with another character on a key alone.</summary>
        internal FakeKeyboardLayout With(Key key, char alone)
        {
            _written[key] = (alone, null, null);
            return this;
        }

        internal static FakeKeyboardLayout Us() => new FakeKeyboardLayout(
            "`1234567890-=", "~!@#$%^&*()_+", "",
            "qwertyuiop[]", "QWERTYUIOP{}", "",
            "asdfghjkl;'", "ASDFGHJKL:\"", "",
            "zxcvbnm,./", "ZXCVBNM<>?", "",
            ".");

        internal static FakeKeyboardLayout Uk() => new FakeKeyboardLayout(
            "`1234567890-=", "¬!\"£$%^&*()_+", "¦   €",
            "qwertyuiop[]", "QWERTYUIOP{}", "  é   úíó",
            "asdfghjkl;'", "ASDFGHJKL:@", "á",
            "zxcvbnm,./", "ZXCVBNM<>?", "",
            ".");

        internal static FakeKeyboardLayout UsInternational() => new FakeKeyboardLayout(
            "`1234567890-=", "~!@#$%^&*()_+", " ¡²³¤€¼½¾‘’¥×",
            "qwertyuiop[]", "QWERTYUIOP{}", "äåé®þüúíóö«»",
            "asdfghjkl;'", "ASDFGHJKL:\"", "áßð     ø¶´",
            "zxcvbnm,./", "ZXCVBNM<>?", "æ ©  ñµç ¿",
            ".")
        {
            Dead = { Key.Tilde, Key.Apostrophe },
        };

        internal static FakeKeyboardLayout German() => new FakeKeyboardLayout(
            "^1234567890ß´", "°!\"§$%&/()=?`", "  ²³   {[]}\\",
            "qwertzuiopü+", "QWERTZUIOPÜ*", "@ €        ~",
            "asdfghjklöä", "ASDFGHJKLÖÄ", "",
            "yxcvbnm,.-", "YXCVBNM;:_", "      µ",
            ",")
        {
            Dead = { Key.Tilde, Key.EqualsSign },
        };

        internal static FakeKeyboardLayout SwissGerman() => new FakeKeyboardLayout(
            "§1234567890'^", "°+\"*ç%&/()=?`", " ¦@#°§¬|¢  ´~",
            "qwertzuiopü¨", "QWERTZUIOPè!", "  €       []",
            "asdfghjklöä", "ASDFGHJKLéà", "          {",
            "yxcvbnm,.-", "YXCVBNM;:_", "",
            ".")
        {
            Dead = { Key.EqualsSign, Key.CloseBraces },
        };

        internal static FakeKeyboardLayout French() => new FakeKeyboardLayout(
            "²&é\"'(-è_çà)=", " 1234567890°+", "  ~#{[|`\\^@]}",
            "azertyuiop^$", "AZERTYUIOP¨£", "  €        ¤",
            "qsdfghjklmù", "QSDFGHJKLM%", "",
            "wxcvbn,;:!", "WXCVBN?./§", "",
            ".")
        {
            Dead = { Key.OpenBraces },
        };

        internal static FakeKeyboardLayout Italian() => new FakeKeyboardLayout(
            "\\1234567890'ì", "|!\"£$%&/()=?^", "     €",
            "qwertyuiopè+", "QWERTYUIOPé*", "  €       []",
            "asdfghjklòà", "ASDFGHJKLç°", "         @#",
            "zxcvbnm,.-", "ZXCVBNM;:_", "",
            ".");

        internal static FakeKeyboardLayout Spanish() => new FakeKeyboardLayout(
            "º1234567890'¡", "ª!\"·$%&/()=?¿", "\\|@#~€¬",
            "qwertyuiop`+", "QWERTYUIOP^*", "  €       []",
            "asdfghjklñ´", "ASDFGHJKLÑ¨", "          {",
            "zxcvbnm,.-", "ZXCVBNM;:_", "",
            ".")
        {
            Dead = { Key.OpenBraces, Key.Apostrophe },
        };

        internal static FakeKeyboardLayout Brazilian() => new FakeKeyboardLayout(
            "'1234567890-=", "\"!@#$%¨&*()_+", " ¹²³£¢¬     §",
            "qwertyuiop´[", "QWERTYUIOP`{", "/?°        ª",
            "asdfghjklç~", "ASDFGHJKLÇ^", "",
            "zxcvbnm,.;", "ZXCVBNM<>:", "  ₢",
            ",")
        {
            Dead = { Key.OpenBraces, Key.Apostrophe },
        };

        internal static FakeKeyboardLayout Turkish() => new FakeKeyboardLayout(
            "\"1234567890*-", "é!'^+%&/()=?_", "<>£#$½ {[]}\\|",
            "qwertyuıopğü", "QWERTYUIOPĞÜ", "@ € ₺  i  ¨~",
            "asdfghjklşi", "ASDFGHJKLŞİ", "æß       ´",
            "zxcvbnmöç.", "ZXCVBNMÖÇ:", "",
            ",");

        internal static FakeKeyboardLayout Hungarian() => new FakeKeyboardLayout(
            "0123456789öüó", "§'\"+!%/=()ÖÜÓ", " ~ˇ^˘°˛`˙´˝¨¸",
            "qwertzuiopőú", "QWERTZUIOPŐÚ", "\\|Ä   €Í  ÷×",
            "asdfghjkléá", "ASDFGHJKLÉÁ", "äđĐ[] íłŁ$ß",
            "yxcvbnm,.-", "YXCVBNM?:_", ">#&@{}<;>*",
            ",");

        internal static FakeKeyboardLayout Lithuanian() => new FakeKeyboardLayout(
            "`ąčęėįšųū90-ž", "~ĄČĘĖĮŠŲŪ()_Ž", " 1234567890 =",
            "qwertyuiop[]", "QWERTYUIOP{}", "  €",
            "asdfghjkl;'", "ASDFGHJKL:\"", "",
            "zxcvbnm,./", "ZXCVBNM<>?", "",
            ",");

        internal static FakeKeyboardLayout Japanese() => new FakeKeyboardLayout(
            " 1234567890-^", " !\"#$%&'() =~", "",
            "qwertyuiop@[", "QWERTYUIOP`{", "",
            "asdfghjkl;:", "ASDFGHJKL+*", "",
            "zxcvbnm,./", "ZXCVBNM<>?", "",
            ".");

        internal static FakeKeyboardLayout Dvorak() => new FakeKeyboardLayout(
            "`1234567890[]", "~!@#$%^&*(){}", "",
            "',.pyfgcrl/=", "\"<>PYFGCRL?+", "",
            "aoeuidhtns-", "AOEUIDHTNS_", "",
            ";qjkxbmwvz", ":QJKXBMWVZ", "",
            ".");

        internal static FakeKeyboardLayout Russian() => new FakeKeyboardLayout(
            "ё1234567890-=", "Ё!\"№;%:?*()_+", "        ₽",
            "йцукенгшщзхъ", "ЙЦУКЕНГШЩЗХЪ", "",
            "фывапролджэ", "ФЫВАПРОЛДЖЭ", "",
            "ячсмитьбю.", "ЯЧСМИТЬБЮ,", "",
            ",");

        internal static FakeKeyboardLayout Greek() => new FakeKeyboardLayout(
            "`1234567890-=", "~!@#$%^&*()_+", "  ²³£§¶ ¤¦°±½",
            ";ςερτυθιοπ[]", ":΅ΕΡΤΥΘΙΟΠ{}", "  €® ¥    «»",
            "ασδφγηξκλ΄'", "ΑΣΔΦΓΗΞΚΛ¨\"", "         ΅",
            "ζχψωβνμ,./", "ΖΧΨΩΒΝΜ<>?", "  ©",
            ",")
        {
            Dead = { Key.SemiColon },
        };

        internal static FakeKeyboardLayout Arabic() => new FakeKeyboardLayout(
            "ذ1234567890-=", " !@#$%^&*)(_+", "",
            "ضصثقفغعهخحجد", "     إ‘÷×؛<>", "",
            "شسيبلاتنمكط", "  ][ أـ،/:\"", " ⃁",
            "ئءؤر ىةوزظ", "~ }{ آ’,.؟", "",
            ".");

        private static char? At(string row, int place) => place < row.Length && row[place] != ' ' ? row[place] : (char?)null;
    }
}
