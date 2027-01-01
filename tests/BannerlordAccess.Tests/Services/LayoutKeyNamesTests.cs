using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The word of a key on the player's own keyboard (round 164): a key stays where it is, and is
    /// said by what the keyboard has there. The layouts are Windows' own, as its tables have them.
    /// </summary>
    public class LayoutKeyNamesTests
    {
        /// <summary>Every key of the mod's with the word the manual gives it, which is its word on a US keyboard.</summary>
        private const string TheManualsWords =
            "Escape=Escape, D1=1, D2=2, D3=3, D4=4, D5=5, D6=6, D7=7, D8=8, D9=9, D0=0, Minus=Minus, EqualsSign=Equals, BackSpace=Backspace, Tab=Tab, "
            + "Q=Q, W=W, E=E, R=R, T=T, Y=Y, U=U, I=I, O=O, P=P, OpenBraces=left bracket, CloseBraces=right bracket, Enter=Enter, LeftControl=Ctrl, "
            + "A=A, S=S, D=D, F=F, G=G, H=H, J=J, K=K, L=L, SemiColon=Semicolon, Apostrophe=Apostrophe, Tilde=Tilde, LeftShift=Shift, "
            + "Z=Z, X=X, C=C, V=V, B=B, N=N, M=M, Comma=Comma, Period=Period, Slash=Slash, RightShift=Shift, NumpadMultiply=Numpad star, LeftAlt=Alt, Space=Space, "
            + "CapsLock=CapsLock, F1=F1, F2=F2, F3=F3, F4=F4, F5=F5, F6=F6, F7=F7, F8=F8, F9=F9, F10=F10, "
            + "Numpad7=Numpad 7, Numpad8=Numpad 8, Numpad9=Numpad 9, NumpadMinus=Numpad minus, Numpad4=Numpad 4, Numpad5=Numpad 5, Numpad6=Numpad 6, "
            + "NumpadPlus=Numpad plus, Numpad1=Numpad 1, Numpad2=Numpad 2, Numpad3=Numpad 3, Numpad0=Numpad 0, NumpadPeriod=Numpad period, F11=F11, "
            + "NumpadEnter=Numpad Enter, RightControl=Ctrl, NumpadSlash=Numpad slash, RightAlt=Alt, "
            + "Home=Home, Up=Up, PageUp=PageUp, Left=Left, Right=Right, End=End, Down=Down, PageDown=PageDown";

        private static IEnumerable<Key> EveryKey => Enum.GetValues(typeof(Key)).Cast<Key>();

        public static TheoryData<string> Layouts
        {
            get
            {
                var layouts = new TheoryData<string>();
                foreach (string name in FakeKeyboardLayout.ByName.Keys)
                {
                    layouts.Add(name);
                }

                return layouts;
            }
        }

        private static string Said(Key key, IKeyboardLayout layout) => LayoutKeyNames.Of(key, layout) ?? UsKeyNames.Of(key);

        /// <summary>The keys whose word is another than on a US keyboard, in the order of the rows: "Y=Z, OpenBraces=Ü".</summary>
        private static string Others(IKeyboardLayout layout) => string.Join(", ", FakeKeyboardLayout.KeysThatWrite
            .Where(key => Said(key, layout) != UsKeyNames.Of(key))
            .Select(key => $"{key}={Said(key, layout)}"));

        /// <summary>
        /// A US keyboard gives some keys their words by itself, a digit and a bracket among them. So
        /// the words are held without one too, as they are said where no layout can be asked.
        /// </summary>
        [Fact]
        public void OnAUsKeyboard_EveryKeyKeepsItsWord_ToTheLetter()
        {
            FakeKeyboardLayout us = FakeKeyboardLayout.Us();
            string Words(Func<Key, string> wordOf) => string.Join(", ", EveryKey.OrderBy(key => (int)key).Select(key => $"{key}={wordOf(key)}"));

            Assert.Equal(TheManualsWords, Words(UsKeyNames.Of));
            Assert.Equal(TheManualsWords, Words(key => Said(key, us)));
        }

        /// <summary>
        /// A key is said by what the keyboard has there: a letter by its capital, and a sign by its
        /// word, which is the US key's own where it has one: "minus" and not "dash".
        /// </summary>
        [Theory]
        [InlineData("US", "")]
        [InlineData("US International", "")]
        [InlineData("UK", "Tilde=grave")]
        [InlineData("German",
            "Tilde=circumflex, Minus=ß, EqualsSign=acute, Y=Z, OpenBraces=Ü, CloseBraces=plus, SemiColon=Ö, Apostrophe=Ä, Z=Y, Slash=minus, "
            + "NumpadPeriod=Numpad comma")]
        [InlineData("Swiss German",
            "Tilde=section sign, Minus=apostrophe, EqualsSign=circumflex, Y=Z, OpenBraces=Ü, CloseBraces=diaeresis, SemiColon=Ö, Apostrophe=Ä, Z=Y, "
            + "Slash=minus")]
        [InlineData("French",
            "Tilde=squared, Minus=right paren, Q=A, W=Z, OpenBraces=circumflex, CloseBraces=dollar, A=Q, SemiColon=M, Apostrophe=Ù, Z=W, M=comma, "
            + "Comma=semicolon, Period=colon, Slash=exclamation mark")]
        [InlineData("Italian",
            "Tilde=backslash, Minus=apostrophe, EqualsSign=Ì, OpenBraces=È, CloseBraces=plus, SemiColon=Ò, Apostrophe=À, Slash=minus")]
        [InlineData("Spanish",
            "Tilde=ordinal sign, Minus=apostrophe, EqualsSign=inverted exclamation mark, OpenBraces=grave, CloseBraces=plus, SemiColon=Ñ, Apostrophe=acute, "
            + "Slash=minus")]
        [InlineData("Brazilian",
            "Tilde=apostrophe, OpenBraces=acute, CloseBraces=left bracket, SemiColon=Ç, Apostrophe=tilde, Slash=semicolon, NumpadPeriod=Numpad comma")]
        [InlineData("Japanese", "EqualsSign=caret, OpenBraces=at, CloseBraces=left bracket, Apostrophe=colon")]
        [InlineData("Dvorak",
            "Minus=left bracket, EqualsSign=right bracket, Q=apostrophe, W=comma, E=period, R=P, T=Y, Y=F, U=G, I=C, O=R, P=L, OpenBraces=slash, CloseBraces=equals, "
            + "S=O, D=E, F=U, G=I, H=D, J=H, K=T, L=N, SemiColon=S, Apostrophe=minus, Z=semicolon, X=Q, C=J, V=K, B=X, N=B, Comma=W, Period=V, Slash=Z")]
        public void AKeyIsSaidByWhatTheKeyboardHasThere(string layout, string others)
        {
            Assert.Equal(others, Others(FakeKeyboardLayout.ByName[layout]()));
        }

        /// <summary>The Turkish keyboard has two letters i: the one without a dot at I's place, whose capital is I, and the one with it, whose capital keeps the dot.</summary>
        [Fact]
        public void TheTwoLettersIOfATurkishKeyboard_HaveTheirOwnCapitals()
        {
            Assert.Equal(
                "Tilde=quote, Minus=star, EqualsSign=minus, OpenBraces=Ğ, CloseBraces=Ü, SemiColon=Ş, Apostrophe=İ, Comma=Ö, Period=Ç, "
                + "Slash=period, NumpadPeriod=Numpad comma",
                Others(FakeKeyboardLayout.Turkish()));
        }

        /// <summary>
        /// The digits' row keeps its digits where the layout has them on the key at all: with Shift
        /// on a French keyboard, with AltGr on a Lithuanian one. A Hungarian keyboard has its 0 above
        /// Tab, and a letter at the place of the 0.
        /// </summary>
        [Theory]
        [InlineData("French", "1 2 3 4 5 6 7 8 9 0")]
        [InlineData("Lithuanian", "1 2 3 4 5 6 7 8 9 0")]
        [InlineData("Hungarian", "1 2 3 4 5 6 7 8 9 Ö")]
        public void TheDigitsRowKeepsItsDigits_WhereTheKeyHasThem(string layout, string said)
        {
            FakeKeyboardLayout keyboard = FakeKeyboardLayout.ByName[layout]();

            Assert.Equal(said, string.Join(" ", new[] { Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9, Key.D0 }.Select(key => Said(key, keyboard))));
        }

        [Fact]
        public void ADigitAtAnotherPlace_IsSaidThere()
        {
            Assert.Equal("0", Said(Key.Tilde, FakeKeyboardLayout.Hungarian()));
        }

        /// <summary>A keyboard of another script has the Latin letters printed beside its own: every key keeps the word the manual gives it.</summary>
        [Theory]
        [InlineData("Russian")]
        [InlineData("Greek")]
        [InlineData("Arabic")]
        public void OnAKeyboardOfAnotherScript_EveryKeyKeepsItsWord(string layout)
        {
            Assert.Equal(string.Empty, Others(FakeKeyboardLayout.ByName[layout]()));
        }

        /// <summary>A name is for one key: whoever hears it can only press that one.</summary>
        [Theory]
        [MemberData(nameof(Layouts))]
        public void NoTwoKeysShareAName(string layout)
        {
            FakeKeyboardLayout keyboard = FakeKeyboardLayout.ByName[layout]();

            string[] shared = EveryKey
                .GroupBy(key => Said(key, keyboard), StringComparer.OrdinalIgnoreCase)
                .Where(name => name.Count() > 1)
                .Select(name => name.Key + ": " + string.Join(", ", name.OrderBy(key => key.ToString(), StringComparer.Ordinal)))
                .OrderBy(line => line, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(new[] { "Alt: LeftAlt, RightAlt", "Ctrl: LeftControl, RightControl", "Shift: LeftShift, RightShift" }, shared);
        }

        /// <summary>The signs that Windows' layouts of the Latin script have on a key alone, read out of its layout libraries: each has a word of its own.</summary>
        [Fact]
        public void EverySignAKeyCanHaveAlone_HasAWordOfItsOwn()
        {
            const string Signs = "!\"#$%&'()*+,-./:;<=?@[\\]^_`{|}~¡§¨«°²´¸º»½¿÷ˇ˛‘’‚“„";

            string?[] words = Signs.Select(sign => LayoutKeyNames.Of(Key.Q, FakeKeyboardLayout.Us().With(Key.Q, sign))).ToArray();

            Assert.DoesNotContain(null, words);
            Assert.Equal(Signs.Length, words.Distinct().Count());
        }

        /// <summary>The key above Tab of a Japanese keyboard writes nothing, and a sign can be one the mod has no word for.</summary>
        [Fact]
        public void AKeyThatWritesNothingTheModCanName_KeepsItsWord()
        {
            Assert.Null(LayoutKeyNames.Of(Key.Tilde, FakeKeyboardLayout.Japanese()));
            Assert.Null(LayoutKeyNames.Of(Key.EqualsSign, FakeKeyboardLayout.Us().With(Key.EqualsSign, '₫')));
        }

        /// <summary>Enter, the arrows, F1 and the rest are the same on every keyboard: only a key that writes something is asked for.</summary>
        [Fact]
        public void AKeyThatWritesNoSignOnAnyKeyboard_IsNotAskedFor()
        {
            FakeKeyboardLayout german = FakeKeyboardLayout.German();

            foreach (Key key in EveryKey.Except(FakeKeyboardLayout.KeysThatWrite))
            {
                Assert.Null(LayoutKeyNames.Of(key, german));
            }

            Assert.Empty(german.Asked);
        }

        [Fact]
        public void WhereTheLayoutCannotBeAsked_EveryKeyKeepsItsWord()
        {
            FakeKeyboardLayout german = FakeKeyboardLayout.German();
            german.Fails = true;

            Assert.Equal(string.Empty, Others(german));
        }
    }
}
