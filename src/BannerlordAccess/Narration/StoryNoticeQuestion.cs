using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Declares the buttons of an overlay that has the keyboard while it is up, and the words that
    /// belong to them (round 159): the story notice, on which the game asks before a lord is
    /// executed. Every name is one of the view model's but a button's Id, which is its widget's in
    /// the movie. What the keys do with it is the same for any overlay that declares this
    /// (<see cref="StoryNoticeButtons"/>).
    /// </summary>
    internal sealed class StoryNoticeQuestion
    {
        /// <param name="title">The notice's title, the question itself.</param>
        /// <param name="description">What it says under it: here what the deed costs, in lines.</param>
        /// <param name="answeredTitle">The title it takes on once a button was pressed that leaves it up; empty where it keeps its own.</param>
        /// <param name="picture">What is null until the notice's picture is made. The game's buttons fail before that.</param>
        /// <param name="buttons">In the order in which they stand on the screen.</param>
        internal StoryNoticeQuestion(string title, string description, string answeredTitle, string picture, params Button[] buttons)
        {
            TitleProperty = title ?? throw new ArgumentNullException(nameof(title));
            DescriptionProperty = description ?? throw new ArgumentNullException(nameof(description));
            AnsweredTitleProperty = answeredTitle ?? throw new ArgumentNullException(nameof(answeredTitle));
            PictureProperty = picture ?? throw new ArgumentNullException(nameof(picture));
            Buttons = buttons ?? throw new ArgumentNullException(nameof(buttons));
        }

        internal string TitleProperty { get; }

        internal string DescriptionProperty { get; }

        internal string AnsweredTitleProperty { get; }

        internal string PictureProperty { get; }

        internal IReadOnlyList<Button> Buttons { get; }

        /// <summary>One of its buttons.</summary>
        internal sealed class Button
        {
            /// <param name="id">The Id of its widget in the movie.</param>
            /// <param name="shown">The flag that the notice has it.</param>
            /// <param name="label">Its text.</param>
            /// <param name="note">What stands under it.</param>
            /// <param name="method">What a press runs in the view model, for a movie in which the widget is not found.</param>
            /// <param name="tooltip">What the mouse shows over it; null for a button without one.</param>
            /// <param name="isEscapes">It calls the notice off, so Escape presses it.</param>
            internal Button(string id, string shown, string label, string note, string method, string? tooltip = null, bool isEscapes = false)
            {
                Id = id ?? throw new ArgumentNullException(nameof(id));
                ShownProperty = shown ?? throw new ArgumentNullException(nameof(shown));
                LabelProperty = label ?? throw new ArgumentNullException(nameof(label));
                NoteProperty = note ?? throw new ArgumentNullException(nameof(note));
                Method = method ?? throw new ArgumentNullException(nameof(method));
                TooltipProperty = tooltip;
                IsEscapes = isEscapes;
            }

            internal string Id { get; }

            internal string ShownProperty { get; }

            internal string LabelProperty { get; }

            internal string NoteProperty { get; }

            internal string Method { get; }

            internal string? TooltipProperty { get; }

            internal bool IsEscapes { get; }
        }
    }
}
