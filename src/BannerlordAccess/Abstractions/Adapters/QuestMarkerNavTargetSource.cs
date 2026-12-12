using System;
using System.Collections;
using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>
    /// The scene's quest markers as navigation targets — the quest icons a sighted
    /// player sees floating over people and doors (Alt-hold name markers). Read live
    /// from the game's own MissionNameMarkerVM (movie 'NameMarker', registered as a
    /// silent companion): every target carrying a quest flag, a tracked-quest state or
    /// a main-story state qualifies; the marker's own name and the shared quest wording
    /// describe it. Positions come from the marker's target object — an Agent, an
    /// entity-bound usable (doors), an area marker, or the private position the
    /// workshop/generic markers hold — all read by reflection: the marker classes live
    /// in SandBox, which the mod never references.
    /// </summary>
    public sealed class QuestMarkerNavTargetSource : IMissionNavTargetSource, INavTargetCategories
    {
        /// <summary>The one category of this source's targets. A look that does not want it passes the source by.</summary>
        private const string Category = NavTargetCategories.Quests;

        private readonly Func<object?> _markerHost;
        private readonly LogService _log;

        public QuestMarkerNavTargetSource(Func<object?> markerHost, LogService log)
        {
            _markerHost = markerHost;
            _log = log;
        }

        /// <summary>Every marker is under "Quest markers".</summary>
        public IReadOnlyList<string> Categories { get; } = new[] { Category };

        public void Collect(List<NavTarget> into)
        {
            if (Mission.Current == null || Agent.Main == null)
            {
                return;
            }

            object? host = _markerHost();
            if (host == null)
            {
                return; // no name-marker layer in this mission (battles, the training field)
            }

            if (!(ReflectionAccess.ReadProperty<object>(host, "Targets", _log) is IList targets))
            {
                return;
            }

            int index = 0;
            foreach (object? marker in targets)
            {
                index++;
                if (marker == null)
                {
                    continue;
                }

                string? questWording = DescribeQuestState(marker);
                if (questWording == null)
                {
                    continue;
                }

                Vec3? position = ResolvePosition(marker);
                if (position == null)
                {
                    _log.Debug($"Quest marker '{marker.GetType().Name}' has no readable position; skipped.");
                    continue;
                }

                string name = ReflectionAccess.ReadProperty<string>(marker, "Name", _log) ?? string.Empty;
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = "Quest marker";
                }

                into.Add(new NavTarget(
                    $"quest:{name}:{index}",
                    $"{name}, {questWording}",
                    position.Value.x, position.Value.y, position.Value.z,
                    Category));
            }
        }

        /// <summary>
        /// The marker's quest relevance in the shared vocabulary; null when the marker
        /// carries no quest state at all (most people and doors).
        /// </summary>
        private string? DescribeQuestState(object marker)
        {
            var flags = new List<int>();
            if (ReflectionAccess.ReadProperty<object>(marker, "Quests", _log) is IList quests)
            {
                foreach (object? quest in quests)
                {
                    if (quest != null)
                    {
                        flags.Add(ReflectionAccess.ReadProperty<int>(quest, "QuestMarkerType", _log));
                    }
                }
            }

            List<string> wordings = QuestMarkerWords.DescribeAll(flags);
            if (ReflectionAccess.ReadProperty<bool>(marker, "IsQuestMainStory", _log)
                && !wordings.Contains("main story quest"))
            {
                wordings.Add("main story quest");
            }

            if (wordings.Count == 0 && ReflectionAccess.ReadProperty<bool>(marker, "IsTracked", _log))
            {
                wordings.Add(QuestMarkerWords.PartOfQuest);
            }

            return wordings.Count == 0 ? null : string.Join(", ", wordings);
        }

        /// <summary>
        /// Mirrors each marker class's own UpdatePosition source (decompile-verified):
        /// agents (their position), entity-bound targets such as doors (the target's
        /// GameEntity.GlobalPosition), area markers (GetPosition()), and the private
        /// position fields of workshop, generic and area-indicator markers.
        /// </summary>
        private Vec3? ResolvePosition(object marker)
        {
            try
            {
                object? target = ReflectionAccess.ReadProperty<object>(marker, "Target", _log);
                if (target is Agent agent)
                {
                    return agent.Position;
                }

                if (target != null)
                {
                    object? entity = ReflectionAccess.ReadProperty<object>(target, "GameEntity", _log);
                    if (entity != null)
                    {
                        return ReflectionAccess.ReadProperty<Vec3>(entity, "GlobalPosition", _log);
                    }

                    if (ReflectionAccess.InvokeParameterlessFunction(target, "GetPosition", _log) is Vec3 areaPosition)
                    {
                        return areaPosition;
                    }
                }

                foreach (string field in new[] { "_position", "_signPosition" })
                {
                    if (ReflectionAccess.ReadProperty<object>(marker, field, _log) is Vec3 stored)
                    {
                        return stored;
                    }
                }

                return null;
            }
            catch (Exception exception)
            {
                _log.Error("Resolving a quest marker position failed.", exception);
                return null;
            }
        }
    }
}
