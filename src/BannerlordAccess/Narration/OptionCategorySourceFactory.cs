using System;
using System.Collections;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>Navigable + adjustable view over one options category.</summary>
    public sealed class OptionListSource
    {
        public OptionListSource(ListSource list, Func<int, int, string?> adjustAt)
        {
            List = list;
            AdjustAt = adjustAt;
        }

        public ListSource List { get; }

        /// <summary>(index, direction) → new value text to announce, or null when not adjustable.</summary>
        public Func<int, int, string?> AdjustAt { get; }
    }

    /// <summary>
    /// Builds a flat, live, group-aware option list from a category ViewModel shaped like
    /// GroupedOptionCategoryVM (BaseOptions + Groups[].Options, verified v1.4.7). The flat
    /// order is BaseOptions first, then each group's options; the first item of each group
    /// announces its group name. Re-enumerated on every call — never cached.
    /// </summary>
    public static class OptionCategorySourceFactory
    {
        public static OptionListSource? TryCreate(object categoryVm, LogService log)
        {
            Type type = categoryVm.GetType();
            if (type.GetProperty("BaseOptions") == null || type.GetProperty("Groups") == null)
            {
                return null; // Not the grouped shape (e.g. the keybinds tab) — caller narrates it as unsupported.
            }

            List<(object Item, string? GroupHeader)> Snapshot()
            {
                var entries = new List<(object, string?)>();
                if (ReflectionAccess.ReadProperty<object>(categoryVm, "BaseOptions", log) is IList baseOptions)
                {
                    foreach (object? item in baseOptions)
                    {
                        if (item != null)
                        {
                            entries.Add((item, null));
                        }
                    }
                }

                if (ReflectionAccess.ReadProperty<object>(categoryVm, "Groups", log) is IList groups)
                {
                    foreach (object? group in groups)
                    {
                        if (group == null)
                        {
                            continue;
                        }

                        string? groupName = ReflectionAccess.ReadProperty<string>(group, "Name", log);
                        bool first = true;
                        if (ReflectionAccess.ReadProperty<object>(group, "Options", log) is IList options)
                        {
                            foreach (object? item in options)
                            {
                                if (item != null)
                                {
                                    entries.Add((item, first ? groupName : null));
                                    first = false;
                                }
                            }
                        }
                    }
                }

                return entries;
            }

            (object Item, string? GroupHeader)? EntryAt(int index)
            {
                List<(object, string?)> entries = Snapshot();
                return index >= 0 && index < entries.Count ? entries[index] : null;
            }

            var list = new ListSource(
                count: () => ReflectionAccess.Guard(log, "option count", 0, () => Snapshot().Count),
                textAt: index => ReflectionAccess.Guard(log, "option text", string.Empty, () =>
                {
                    var entry = EntryAt(index);
                    return entry == null ? string.Empty : ComposeText(entry.Value.Item, entry.Value.GroupHeader, log);
                }),
                isDisabledAt: index => ReflectionAccess.Guard(log, "option enabled flag", false, () =>
                {
                    var entry = EntryAt(index);
                    return entry != null && !ReflectionAccess.ReadProperty<bool>(entry.Value.Item, "IsEnabled", log);
                }),
                isHiddenAt: _ => false,
                marksAt: index => ReflectionAccess.Guard(log, "option marks", RowMarks.None, () =>
                {
                    var entry = EntryAt(index);
                    return entry == null
                        ? RowMarks.None
                        : OptionItemReader.MarksOf(entry.Value.Item) | (entry.Value.GroupHeader != null ? RowMarks.SectionStart : RowMarks.None);
                }),
                activationRefusalAt: index => ReflectionAccess.Guard<string?>(log, "option without a press", null, () =>
                {
                    var entry = EntryAt(index);
                    return entry == null ? null : OptionItemReader.WhyNothingIsPressed(entry.Value.Item);
                }),
                activateAt: index => ReflectionAccess.Guard<object?>(log, "option activation", null, () =>
                {
                    var entry = EntryAt(index);
                    if (entry != null)
                    {
                        OptionItemReader.Activate(entry.Value.Item, log);
                    }

                    return null;
                }));

            string? AdjustAt(int index, int direction)
            {
                return ReflectionAccess.Guard<string?>(log, "option adjustment", null, () =>
                {
                    var entry = EntryAt(index);
                    return entry == null ? null : OptionItemReader.Adjust(entry.Value.Item, direction, log);
                });
            }

            return new OptionListSource(list, AdjustAt);
        }

        private static string ComposeText(object item, string? groupHeader, LogService log)
        {
            var segments = new List<string>(3);
            string? name = ReflectionAccess.ReadProperty<string>(item, "Name", log);
            if (!string.IsNullOrEmpty(name))
            {
                segments.Add(name!);
            }

            string typeLabel = OptionItemReader.DescribeType(item, log);
            if (typeLabel.Length > 0)
            {
                segments.Add(typeLabel);
            }

            string value = OptionItemReader.DescribeValue(item, log);
            if (value.Length > 0)
            {
                segments.Add(value);
            }

            string text = string.Join(", ", segments);
            return groupHeader == null ? text : OptionWords.FirstRowOfGroup(groupHeader, text);
        }
    }
}
