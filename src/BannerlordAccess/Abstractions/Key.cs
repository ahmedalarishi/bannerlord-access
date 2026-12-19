namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The keys the mod polls, with the game's own key codes baked in at compile time:
    /// each member equals the matching TaleWorlds InputKey value, so GameInputSource
    /// casts straight through. Naming our own enum keeps the catalog of the mod's keys
    /// (Services/KeyActions) and the key tables free of game types, which is what lets
    /// them run under the offline tests.
    /// </summary>
    public enum Key
    {
        Up = (int)TaleWorlds.InputSystem.InputKey.Up,
        Down = (int)TaleWorlds.InputSystem.InputKey.Down,
        Left = (int)TaleWorlds.InputSystem.InputKey.Left,
        Right = (int)TaleWorlds.InputSystem.InputKey.Right,
        Home = (int)TaleWorlds.InputSystem.InputKey.Home,
        End = (int)TaleWorlds.InputSystem.InputKey.End,
        PageUp = (int)TaleWorlds.InputSystem.InputKey.PageUp,
        PageDown = (int)TaleWorlds.InputSystem.InputKey.PageDown,
        Enter = (int)TaleWorlds.InputSystem.InputKey.Enter,
        NumpadEnter = (int)TaleWorlds.InputSystem.InputKey.NumpadEnter,
        Escape = (int)TaleWorlds.InputSystem.InputKey.Escape,
        Space = (int)TaleWorlds.InputSystem.InputKey.Space,
        Tab = (int)TaleWorlds.InputSystem.InputKey.Tab,
        BackSpace = (int)TaleWorlds.InputSystem.InputKey.BackSpace,
        Slash = (int)TaleWorlds.InputSystem.InputKey.Slash,
        Period = (int)TaleWorlds.InputSystem.InputKey.Period,
        Comma = (int)TaleWorlds.InputSystem.InputKey.Comma,
        Apostrophe = (int)TaleWorlds.InputSystem.InputKey.Apostrophe,
        Tilde = (int)TaleWorlds.InputSystem.InputKey.Tilde,
        SemiColon = (int)TaleWorlds.InputSystem.InputKey.SemiColon,
        Minus = (int)TaleWorlds.InputSystem.InputKey.Minus,

        // The game calls it Equals; here that name would hide the method every value has.
        EqualsSign = (int)TaleWorlds.InputSystem.InputKey.Equals,
        CapsLock = (int)TaleWorlds.InputSystem.InputKey.CapsLock,
        OpenBraces = (int)TaleWorlds.InputSystem.InputKey.OpenBraces,
        CloseBraces = (int)TaleWorlds.InputSystem.InputKey.CloseBraces,
        LeftControl = (int)TaleWorlds.InputSystem.InputKey.LeftControl,
        RightControl = (int)TaleWorlds.InputSystem.InputKey.RightControl,
        LeftShift = (int)TaleWorlds.InputSystem.InputKey.LeftShift,
        RightShift = (int)TaleWorlds.InputSystem.InputKey.RightShift,

        // Windows' and the engine's. The mod only looks whether one is held (round 149).
        LeftAlt = (int)TaleWorlds.InputSystem.InputKey.LeftAlt,
        RightAlt = (int)TaleWorlds.InputSystem.InputKey.RightAlt,
        A = (int)TaleWorlds.InputSystem.InputKey.A,
        B = (int)TaleWorlds.InputSystem.InputKey.B,
        C = (int)TaleWorlds.InputSystem.InputKey.C,
        D = (int)TaleWorlds.InputSystem.InputKey.D,
        E = (int)TaleWorlds.InputSystem.InputKey.E,
        F = (int)TaleWorlds.InputSystem.InputKey.F,
        G = (int)TaleWorlds.InputSystem.InputKey.G,
        H = (int)TaleWorlds.InputSystem.InputKey.H,
        I = (int)TaleWorlds.InputSystem.InputKey.I,
        J = (int)TaleWorlds.InputSystem.InputKey.J,
        K = (int)TaleWorlds.InputSystem.InputKey.K,
        L = (int)TaleWorlds.InputSystem.InputKey.L,
        M = (int)TaleWorlds.InputSystem.InputKey.M,
        N = (int)TaleWorlds.InputSystem.InputKey.N,
        O = (int)TaleWorlds.InputSystem.InputKey.O,
        P = (int)TaleWorlds.InputSystem.InputKey.P,
        Q = (int)TaleWorlds.InputSystem.InputKey.Q,
        R = (int)TaleWorlds.InputSystem.InputKey.R,
        S = (int)TaleWorlds.InputSystem.InputKey.S,
        T = (int)TaleWorlds.InputSystem.InputKey.T,
        U = (int)TaleWorlds.InputSystem.InputKey.U,
        V = (int)TaleWorlds.InputSystem.InputKey.V,
        W = (int)TaleWorlds.InputSystem.InputKey.W,
        X = (int)TaleWorlds.InputSystem.InputKey.X,
        Y = (int)TaleWorlds.InputSystem.InputKey.Y,
        Z = (int)TaleWorlds.InputSystem.InputKey.Z,
        D0 = (int)TaleWorlds.InputSystem.InputKey.D0,
        D1 = (int)TaleWorlds.InputSystem.InputKey.D1,
        D2 = (int)TaleWorlds.InputSystem.InputKey.D2,
        D3 = (int)TaleWorlds.InputSystem.InputKey.D3,
        D4 = (int)TaleWorlds.InputSystem.InputKey.D4,
        D5 = (int)TaleWorlds.InputSystem.InputKey.D5,
        D6 = (int)TaleWorlds.InputSystem.InputKey.D6,
        D7 = (int)TaleWorlds.InputSystem.InputKey.D7,
        D8 = (int)TaleWorlds.InputSystem.InputKey.D8,
        D9 = (int)TaleWorlds.InputSystem.InputKey.D9,
        F1 = (int)TaleWorlds.InputSystem.InputKey.F1,
        F2 = (int)TaleWorlds.InputSystem.InputKey.F2,
        F3 = (int)TaleWorlds.InputSystem.InputKey.F3,
        F4 = (int)TaleWorlds.InputSystem.InputKey.F4,
        F5 = (int)TaleWorlds.InputSystem.InputKey.F5,
        F6 = (int)TaleWorlds.InputSystem.InputKey.F6,
        F7 = (int)TaleWorlds.InputSystem.InputKey.F7,
        F8 = (int)TaleWorlds.InputSystem.InputKey.F8,
        F9 = (int)TaleWorlds.InputSystem.InputKey.F9,

        // Free for a key a player chooses (round 153): the game reads F10 only in multiplayer.
        F10 = (int)TaleWorlds.InputSystem.InputKey.F10,
        F11 = (int)TaleWorlds.InputSystem.InputKey.F11,

        // The numpad's digits: the fight's second set of keys, and the hearing quiz's
        // compass (round 106).
        Numpad0 = (int)TaleWorlds.InputSystem.InputKey.Numpad0,
        Numpad1 = (int)TaleWorlds.InputSystem.InputKey.Numpad1,
        Numpad2 = (int)TaleWorlds.InputSystem.InputKey.Numpad2,
        Numpad3 = (int)TaleWorlds.InputSystem.InputKey.Numpad3,
        Numpad4 = (int)TaleWorlds.InputSystem.InputKey.Numpad4,
        Numpad5 = (int)TaleWorlds.InputSystem.InputKey.Numpad5,
        Numpad6 = (int)TaleWorlds.InputSystem.InputKey.Numpad6,
        Numpad7 = (int)TaleWorlds.InputSystem.InputKey.Numpad7,
        Numpad8 = (int)TaleWorlds.InputSystem.InputKey.Numpad8,
        Numpad9 = (int)TaleWorlds.InputSystem.InputKey.Numpad9,

        // The numpad's signs, for a key a player chooses (round 153, the owner's word). With
        // NumLock on the screen reader leaves them to the game. In a scene the plus and the
        // minus are the game's camera zoom (CombatHotKeyCategory 28 and 29, read from the
        // game's code, v1.5.7).
        NumpadPlus = (int)TaleWorlds.InputSystem.InputKey.NumpadPlus,
        NumpadMinus = (int)TaleWorlds.InputSystem.InputKey.NumpadMinus,
        NumpadMultiply = (int)TaleWorlds.InputSystem.InputKey.NumpadMultiply,
        NumpadSlash = (int)TaleWorlds.InputSystem.InputKey.NumpadSlash,
        NumpadPeriod = (int)TaleWorlds.InputSystem.InputKey.NumpadPeriod,
    }
}
