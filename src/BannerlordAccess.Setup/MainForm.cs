using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BannerlordAccess.Setup
{
    /// <summary>
    /// The setup window: a column of buttons and a message log. Standard Windows
    /// controls, so a screen reader reads each button as Tab reaches it, the Yes/No
    /// questions are ordinary message boxes, and every message is also spoken through
    /// Tolk and appended to the log, which Tab reaches too for re-reading. Actions run
    /// on a worker thread with the buttons disabled; speech and questions come back to
    /// the window's own thread.
    /// </summary>
    internal sealed class MainForm : Form, IUserInterface
    {
        private readonly SetupActions _actions;
        private readonly TextBox _log;
        private readonly Button[] _buttons;

        public MainForm(string programDirectory)
        {
            _actions = new SetupActions(programDirectory, this);

            Text = "Bannerlord Access setup";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = SystemFonts.MessageBoxFont ?? Font;
            ClientSize = new Size(640, 520);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                Padding = new Padding(12),
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            Controls.Add(layout);

            var heading = new Label
            {
                Text = "Bannerlord Access setup, experimental version " + SetupActions.Version + ". Tab moves between the buttons; Enter presses one.",
                AutoSize = true,
                MaximumSize = new Size(600, 0),
                Margin = new Padding(0, 0, 0, 10),
            };
            layout.Controls.Add(heading);

            _buttons = new[]
            {
                MakeButton("Install or repair the mod", "Downloads the mod, puts it into your Steam copy of Bannerlord and keeps Harmony current.", () => _actions.Install()),
                MakeButton("Check for updates", "Asks GitHub for a newer version and offers to install it.", () => _actions.CheckForUpdates(askToInstall: true)),
                MakeButton("Make Steam's Play button start the game with the mod", "Changes one Steam setting for Bannerlord. Steam closes and reopens by itself once.", () => _actions.SetUpSteamPlay()),
                MakeButton("Copy the Steam setting to the clipboard", "For pasting into Steam yourself: Library, right-click Bannerlord, Properties, General, Launch Options.", CopySteamSetting),
                MakeButton("Use the normal launcher again", "Removes the Steam setting; the Play button opens the game's own launcher.", () => _actions.UndoSteamPlay()),
                MakeButton("Show what is installed", "Reports the installed version, Harmony, and the Play button.", () => _actions.Status()),
            };
            foreach (Button button in _buttons)
            {
                layout.Controls.Add(button);
            }

            _achievements = new CheckBox
            {
                Text = "Enable Steam achievements (unofficial, off by default)",
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 4),
                AccessibleDescription = "Skips the game's unofficial-modules achievement check. Cheats still disable achievements.",
            };
            _achievements.CheckedChanged += OnAchievementsToggled;
            layout.Controls.Add(_achievements);

            layout.Controls.Add(new Label
            {
                Text = "By default the game turns Steam achievements off whenever an unofficial module is loaded, and this mod is one. "
                    + "With this box checked, the mod skips that single check, so achievements work as in an unmodified game. "
                    + "Cheat detection is untouched: using cheats still disables them, as the game intends.",
                AutoSize = true,
                MaximumSize = new Size(600, 0),
                Margin = new Padding(0, 0, 0, 4),
            });
            layout.Controls.Add(new Label
            {
                Text = "Warning: this is not an official TaleWorlds feature. It changes how the game applies its own achievement policy, "
                    + "and turning it on is the player's own decision. Uncheck it and the game's normal rule returns. "
                    + "Changes take effect the next time the game starts.",
                AutoSize = true,
                MaximumSize = new Size(600, 0),
                Margin = new Padding(0, 0, 0, 10),
            });

            _warSails = new CheckBox
            {
                Text = "Start with War Sails",
                AutoSize = true,
                Visible = false,
                Margin = new Padding(0, 8, 0, 4),
                AccessibleDescription = AboutWarSails,
            };
            _warSails.CheckedChanged += OnWarSailsToggled;
            layout.Controls.Add(_warSails);

            _aboutWarSails = new Label
            {
                Text = AboutWarSails,
                AutoSize = true,
                Visible = false,
                MaximumSize = new Size(600, 0),
                Margin = new Padding(0, 0, 0, 10),
            };
            layout.Controls.Add(_aboutWarSails);

            var exit = new Button { Text = "Exit", AutoSize = true, Margin = new Padding(0, 0, 0, 10), MinimumSize = new Size(600, 32) };
            exit.Click += (_, __) => Close();
            layout.Controls.Add(exit);

            _log = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                AccessibleName = "Messages",
                AccessibleDescription = "Everything the setup program has said, newest at the bottom.",
                Size = new Size(600, 150),
                MinimumSize = new Size(600, 150),
                TabStop = true,
            };
            layout.Controls.Add(_log);

            Load += (_, __) =>
            {
                SetBox(_achievements, _actions.AchievementsEnabled());
                if (_actions.IsWarSailsInstalled())
                {
                    SetBox(_warSails, _actions.StartsWithWarSails());
                    _warSails.Visible = true;
                    _aboutWarSails.Visible = true;
                    ClientSize = new Size(
                        ClientSize.Width,
                        ClientSize.Height + _warSails.PreferredSize.Height + _warSails.Margin.Vertical
                            + _aboutWarSails.PreferredSize.Height + _aboutWarSails.Margin.Vertical);
                }

                _buttons[0].Focus();
                Say("Bannerlord Access setup. Tab moves between the buttons, Enter presses one.");
                if (Speech.Unavailable != null)
                {
                    // Nothing is spoken by the program itself then; a screen reader still
                    // reads the window, and this line says why for whoever looks.
                    _log.AppendText(Speech.Unavailable + " A screen reader still reads this window." + Environment.NewLine);
                }
            };
        }

        /// <summary>Read by a screen reader with the box, and written under it.</summary>
        private const string AboutWarSails =
            "The mod was never tried with this expansion, so its ships and ports may stay silent. "
            + "A campaign keeps the choice it was started with: one begun without War Sails does not load with it, and the other way round. "
            + "Changes take effect the next time the game starts.";

        private readonly CheckBox _achievements;

        /// <summary>The box of the paid expansion and the words under it: shown only where it is installed.</summary>
        private readonly CheckBox _warSails;
        private readonly Label _aboutWarSails;

        private bool _settingCheckbox;

        /// <summary>Puts a box to what the settings say. That is no choice of the player's, so nothing is written.</summary>
        private void SetBox(CheckBox box, bool value)
        {
            _settingCheckbox = true;
            box.Checked = value;
            _settingCheckbox = false;
        }

        private void OnWarSailsToggled(object? sender, EventArgs e)
        {
            if (!_settingCheckbox && !_actions.SetStartWithWarSails(_warSails.Checked))
            {
                SetBox(_warSails, !_warSails.Checked);
            }
        }

        private void OnAchievementsToggled(object? sender, EventArgs e)
        {
            if (_settingCheckbox)
            {
                return;
            }

            bool wanted = _achievements.Checked;
            if (wanted && !Ask("Enable Steam achievements while the mod is loaded? This skips the game's unofficial-modules check only; cheats still disable achievements. It is not an official feature and is your own decision."))
            {
                SetBox(_achievements, false);
                return;
            }

            if (!_actions.SetAchievements(wanted))
            {
                SetBox(_achievements, !wanted);
            }
        }

        public void Say(string text)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(Say), text);
                return;
            }

            _log.AppendText(text + Environment.NewLine);
            Speech.Speak(text);
        }

        public bool Ask(string question)
        {
            if (InvokeRequired)
            {
                return (bool)Invoke(new Func<string, bool>(Ask), question);
            }

            _log.AppendText(question + Environment.NewLine);
            Speech.Speak(question);
            DialogResult answer = MessageBox.Show(this, question, "Bannerlord Access setup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            bool yes = answer == DialogResult.Yes;
            _log.AppendText((yes ? "Yes." : "No.") + Environment.NewLine);
            return yes;
        }

        private Button MakeButton(string text, string description, Func<bool> action)
        {
            var button = new Button
            {
                Text = text,
                AccessibleDescription = description,
                AutoSize = true,
                MinimumSize = new Size(600, 32),
                Margin = new Padding(0, 0, 0, 6),
                TextAlign = ContentAlignment.MiddleLeft,
            };
            button.Click += (_, __) => Run(button, action);
            return button;
        }

        private void Run(Button pressed, Func<bool> action)
        {
            SetBusy(true);
            Task.Run(() =>
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    Say("Something went wrong: " + exception.Message);
                }
            }).ContinueWith(_ =>
            {
                SetBusy(false);
                pressed.Focus();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SetBusy(bool busy)
        {
            foreach (Button button in _buttons)
            {
                button.Enabled = !busy;
            }

            UseWaitCursor = busy;
        }

        private bool CopySteamSetting()
        {
            string? setting = _actions.SteamSettingText();
            if (setting == null)
            {
                return false;
            }

            if (InvokeRequired)
            {
                Invoke(new Action(() => Clipboard.SetText(setting)));
            }
            else
            {
                Clipboard.SetText(setting);
            }

            Say("Copied. In Steam, open your Library, right-click Mount and Blade II Bannerlord, choose Properties, then General, and paste it into Launch Options. The Play button then starts the game with the mod, without closing Steam.");
            return true;
        }
    }
}
