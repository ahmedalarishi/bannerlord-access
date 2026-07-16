using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess.Input
{
    /// <summary>
    /// On-demand campaign status keys, active only while the campaign map screen is on top.
    /// F6 date/time, F7 gold and party, F8 location, F9 character stats. F5 is bound by the
    /// map (verified from MapHotKeyCategory); F6-F9 are free there.
    /// </summary>
    public sealed class MapStatusHotkeys
    {
        internal const string MapScreenTypeFullName = "SandBox.View.Map.MapScreen";

        private readonly ICampaignStatusProvider _status;
        private readonly IScreenReaderService _screenReader;

        public MapStatusHotkeys(ICampaignStatusProvider status, IScreenReaderService screenReader)
        {
            _status = status;
            _screenReader = screenReader;
        }

        public void Tick()
        {
            if (ScreenManager.TopScreen?.GetType().FullName != MapScreenTypeFullName)
            {
                return;
            }

            if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F6))
            {
                Announce(_status.ReadDateAndTime());
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F7))
            {
                Announce(_status.ReadResources());
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F8))
            {
                Announce(_status.ReadLocation());
            }
            else if (TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey.F9))
            {
                Announce(_status.ReadCharacterStats());
            }
        }

        private void Announce(string? text)
        {
            _screenReader.Announce(text ?? "Status not available.", AnnouncementPriority.Interrupt);
        }
    }
}
