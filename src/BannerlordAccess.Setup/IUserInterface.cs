namespace BannerlordAccess.Setup
{
    /// <summary>
    /// What the setup actions need from whoever shows them: a way to say something and
    /// a way to ask a yes-or-no question. The window answers with a message log, speech
    /// and a Yes/No dialog; the quiet verbs answer with standard output and a key.
    /// </summary>
    internal interface IUserInterface
    {
        void Say(string text);

        bool Ask(string question);
    }
}
