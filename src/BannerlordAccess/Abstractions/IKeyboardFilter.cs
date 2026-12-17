namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The place in front of the game's keyboard (round 148): whatever stands there answers
    /// every question the game has about a key. The adapter is GameKeyboardFilter. While the
    /// mod's filter stands there, the game is told what an <see cref="IKeyJudge"/> says.
    /// Each member may throw where the game is not as the adapter expects it; the one who
    /// keeps the filter, Services/KeyFilterKeeper, logs it and goes on without a filter.
    /// </summary>
    public interface IKeyboardFilter
    {
        /// <summary>What the game asks for its keys now, by the name of its type: for the log, when the game does not ask the filter.</summary>
        string StandingThere { get; }

        /// <summary>Puts the filter there: from then on the game is told what the judge says.</summary>
        void PutIn(IKeyJudge judge);

        /// <summary>Takes the filter away: the game asks its keyboard itself, as it does without the mod.</summary>
        void TakeOut();

        /// <summary>How long one question takes without the filter and with it, in microseconds. Only while the filter stands there.</summary>
        (double Without, double With) TimeOfAQuestion();
    }

    /// <summary>Decides what the game is told of its keyboard (round 148). Services/KeyClaims does.</summary>
    public interface IKeyJudge
    {
        /// <summary>What the game is told of a key. The same for every question: whether it went down, is down or came up.</summary>
        /// <param name="keyboardSays">What the keyboard itself answers.</param>
        bool Tell(Key key, bool keyboardSays);

        /// <summary>The game has read its keyboard anew: a frame begins.</summary>
        void NextFrame();
    }
}
