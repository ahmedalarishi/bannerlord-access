using System;

namespace BannerlordAccess.Setup
{
    /// <summary>The quiet verbs' face: standard output plus speech, and a Y or N key for questions.</summary>
    internal sealed class ConsoleInterface : IUserInterface
    {
        public void Say(string text)
        {
            Console.WriteLine(text);
            Speech.Speak(text);
        }

        public bool Ask(string question)
        {
            Say(question + " Press Y for yes or N for no.");
            while (true)
            {
                char key;
                try
                {
                    key = Console.ReadKey(intercept: true).KeyChar;
                }
                catch (InvalidOperationException)
                {
                    string? line = Console.ReadLine();
                    key = string.IsNullOrEmpty(line) ? 'n' : line![0];
                }

                if (key == 'y' || key == 'Y')
                {
                    Say("Yes.");
                    return true;
                }

                if (key == 'n' || key == 'N' || key == '\u001b')
                {
                    Say("No.");
                    return false;
                }
            }
        }
    }
}
