using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The eight directions of the hearing quiz, and the numpad as their compass (round
    /// 106, step 1c of the sound engine). The key that lies in a direction on the pad
    /// stands for that direction: 8 ahead, 6 right, 2 behind, 4 left, the corners between.
    /// Directions are numbered clockwise from ahead, 0 to 7, forty-five degrees apart.
    /// </summary>
    internal static class QuizCompass
    {
        public const int Directions = 8;

        /// <summary>The answer "I cannot tell" (the 0 key): counted by itself, never as a direction.</summary>
        public const int CannotTell = -1;

        private static readonly string[] Names =
        {
            "ahead", "ahead and to the right", "right", "behind and to the right",
            "behind", "behind and to the left", "left", "ahead and to the left",
        };

        public static string Name(int direction) => direction == CannotTell ? "could not tell" : Names[direction];

        /// <summary>Degrees clockwise from straight ahead.</summary>
        public static double Degrees(int direction) => direction * 45.0;

        /// <summary>The direction a numpad digit stands for; null for 5 and 0, which are no directions.</summary>
        public static int? FromNumpad(int digit)
        {
            switch (digit)
            {
                case 8: return 0;
                case 9: return 1;
                case 6: return 2;
                case 3: return 3;
                case 2: return 4;
                case 1: return 5;
                case 4: return 6;
                case 7: return 7;
                default: return null;
            }
        }

        /// <summary>How far apart two directions are, counted the short way around: 0 to 4.</summary>
        public static int Steps(int from, int to)
        {
            int around = Math.Abs(from - to) % Directions;
            return Math.Min(around, Directions - around);
        }

        /// <summary>
        /// Ahead taken for behind or the other way: the answer is the truth mirrored across
        /// the line through the ears. Straight right and straight left lie on that line and
        /// have no mirror.
        /// </summary>
        public static bool IsFrontBackSwap(int truth, int answer)
        {
            return answer != truth && answer == Mod(4 - truth);
        }

        /// <summary>Left taken for right or the other way: the truth mirrored across the line through the nose.</summary>
        public static bool IsLeftRightSwap(int truth, int answer)
        {
            return answer != truth && answer == Mod(-truth);
        }

        /// <summary>Whether a direction has another side to be mixed up with front to back.</summary>
        public static bool HasFrontBackMirror(int direction) => Mod(4 - direction) != direction;

        private static int Mod(int value) => ((value % Directions) + Directions) % Directions;
    }

    /// <summary>One answered sound of a scored round.</summary>
    internal readonly struct QuizAnswer
    {
        public QuizAnswer(int truth, int answer, double seconds, int replays)
        {
            Truth = truth;
            Answer = answer;
            Seconds = seconds;
            Replays = replays;
        }

        /// <summary>Where the sound was.</summary>
        public int Truth { get; }

        /// <summary>What was answered: a direction, or <see cref="QuizCompass.CannotTell"/>.</summary>
        public int Answer { get; }

        /// <summary>From the sound's start to the answer.</summary>
        public double Seconds { get; }

        /// <summary>How often the sound was asked for again before the answer.</summary>
        public int Replays { get; }
    }

    /// <summary>
    /// A scored round in numbers, and the two marks it is held to. The marks were fixed
    /// before any round was played (the plan, round 100): nine in ten answers within one
    /// step of the truth, and ahead mixed up with behind at most one time in ten, counted
    /// over the sounds that have another side to be mixed up with.
    /// </summary>
    internal sealed class QuizResult
    {
        private readonly int[,] _table = new int[QuizCompass.Directions, QuizCompass.Directions + 1];

        private QuizResult()
        {
        }

        public int Total { get; private set; }

        public int Right { get; private set; }

        public int WithinOneStep { get; private set; }

        public int FrontBackSwaps { get; private set; }

        /// <summary>How many of the sounds could have been mixed up front to back at all.</summary>
        public int FrontBackChances { get; private set; }

        public int LeftRightSwaps { get; private set; }

        public int CouldNotTell { get; private set; }

        public double MedianSeconds { get; private set; }

        public bool MeetsDirectionMark => Total > 0 && WithinOneStep * 10 >= Total * 9;

        public bool MeetsFrontBackMark => FrontBackSwaps * 10 <= FrontBackChances;

        /// <summary>How often a sound from one direction was answered with another (or with "cannot tell").</summary>
        public int Count(int truth, int answer) => _table[truth, answer == QuizCompass.CannotTell ? QuizCompass.Directions : answer];

        public static QuizResult From(IReadOnlyList<QuizAnswer> answers)
        {
            var result = new QuizResult();
            foreach (QuizAnswer answer in answers)
            {
                result.Total++;
                result._table[answer.Truth, answer.Answer == QuizCompass.CannotTell ? QuizCompass.Directions : answer.Answer]++;
                if (QuizCompass.HasFrontBackMirror(answer.Truth))
                {
                    result.FrontBackChances++;
                }

                if (answer.Answer == QuizCompass.CannotTell)
                {
                    result.CouldNotTell++;
                    continue;
                }

                int steps = QuizCompass.Steps(answer.Truth, answer.Answer);
                if (steps == 0)
                {
                    result.Right++;
                }

                if (steps <= 1)
                {
                    result.WithinOneStep++;
                }

                if (QuizCompass.IsFrontBackSwap(answer.Truth, answer.Answer))
                {
                    result.FrontBackSwaps++;
                }

                if (QuizCompass.IsLeftRightSwap(answer.Truth, answer.Answer))
                {
                    result.LeftRightSwaps++;
                }
            }

            if (answers.Count > 0)
            {
                List<double> times = answers.Select(answer => answer.Seconds).OrderBy(seconds => seconds).ToList();
                result.MedianSeconds = times[times.Count / 2];
            }

            return result;
        }

        /// <summary>The round in a few spoken sentences: the counts, the mix-ups, the hardest direction, the marks.</summary>
        public string Summary()
        {
            if (Total == 0)
            {
                return "No sound was answered.";
            }

            var text = new StringBuilder();
            text.Append(Right).Append(" of ").Append(Total).Append(" right");
            if (WithinOneStep != Right)
            {
                text.Append(", ").Append(WithinOneStep).Append(" within one step");
            }

            text.Append(". ");
            text.Append(FrontBackSwaps == 0
                ? "Ahead and behind never mixed up. "
                : $"Ahead and behind mixed up {Times(FrontBackSwaps)}. ");
            if (LeftRightSwaps > 0)
            {
                text.Append($"Left and right mixed up {Times(LeftRightSwaps)}. ");
            }

            if (CouldNotTell > 0)
            {
                text.Append("Could not tell: ").Append(CouldNotTell).Append(". ");
            }

            string? hardest = Hardest();
            if (hardest != null)
            {
                text.Append(hardest).Append(' ');
            }

            if (MeetsDirectionMark && MeetsFrontBackMark)
            {
                text.Append("Both marks met.");
            }
            else
            {
                if (!MeetsDirectionMark)
                {
                    text.Append("Mark missed: fewer than nine in ten within one step.");
                }

                if (!MeetsFrontBackMark)
                {
                    text.Append(MeetsDirectionMark ? string.Empty : " ");
                    text.Append("Mark missed: ahead and behind mixed up more than one time in ten.");
                }
            }

            return text.ToString();
        }

        /// <summary>One line for each direction that was played: how it was heard. For the log.</summary>
        public IEnumerable<string> TableLines()
        {
            for (int truth = 0; truth < QuizCompass.Directions; truth++)
            {
                int played = 0;
                var heard = new List<string>();
                for (int answer = 0; answer <= QuizCompass.Directions; answer++)
                {
                    int count = _table[truth, answer];
                    played += count;
                    if (count > 0)
                    {
                        heard.Add((answer == QuizCompass.Directions ? "could not tell" : QuizCompass.Name(answer)) + " " + count);
                    }
                }

                if (played > 0)
                {
                    yield return $"{QuizCompass.Name(truth)}: {played} sounds, {_table[truth, truth]} right; heard as {string.Join(", ", heard)}";
                }
            }
        }

        /// <summary>The direction with the smallest share of right answers, and what it was mostly taken for. Null when nothing was wrong.</summary>
        private string? Hardest()
        {
            int hardest = -1;
            double worstShare = 1;
            for (int truth = 0; truth < QuizCompass.Directions; truth++)
            {
                int played = 0;
                for (int answer = 0; answer <= QuizCompass.Directions; answer++)
                {
                    played += _table[truth, answer];
                }

                if (played == 0)
                {
                    continue;
                }

                double share = _table[truth, truth] / (double)played;
                if (share < worstShare)
                {
                    worstShare = share;
                    hardest = truth;
                }
            }

            if (hardest < 0)
            {
                return null;
            }

            int total = 0, mostly = -1, mostlyCount = 0;
            for (int answer = 0; answer <= QuizCompass.Directions; answer++)
            {
                total += _table[hardest, answer];
                if (answer != hardest && answer < QuizCompass.Directions && _table[hardest, answer] > mostlyCount)
                {
                    mostlyCount = _table[hardest, answer];
                    mostly = answer;
                }
            }

            string taken = mostly >= 0 ? $", mostly taken for {QuizCompass.Name(mostly)}" : string.Empty;
            return $"Hardest: {QuizCompass.Name(hardest)}, {_table[hardest, hardest]} of {total} right{taken}.";
        }

        private static string Times(int count) => count == 1 ? "1 time" : count + " times";
    }
}
