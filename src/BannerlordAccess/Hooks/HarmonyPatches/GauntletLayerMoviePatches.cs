using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;

namespace BannerlordAccess.Hooks.HarmonyPatches
{
    /// <summary>
    /// Routes a ViewModel's change events into the coordinator. TW setters fire only the
    /// typed OnPropertyChangedWithValue overloads (verified) — the generic class-typed event
    /// covers strings; plain PropertyChanged is subscribed as well for completeness.
    /// Subscribed only for screens whose descriptor declares ReannounceOnPropertyChange.
    /// </summary>
    internal static class ViewModelChangeRouting
    {
        /// <summary>
        /// Attaches to EVERY typed change event a ViewModel exposes. TW setters fire only
        /// the variant matching the property's type (bool properties fire ONLY
        /// PropertyChangedWithBoolValue, etc. — the verified-API caveat), so all of them
        /// must be covered or bool/number changes go unheard.
        /// </summary>
        private sealed class Subscription
        {
            private PropertyChangedWithValueEventHandler? _withValue;
            private PropertyChangedWithBoolValueEventHandler? _withBool;
            private PropertyChangedWithIntValueEventHandler? _withInt;
            private PropertyChangedWithFloatValueEventHandler? _withFloat;
            private PropertyChangedWithUIntValueEventHandler? _withUInt;
            private PropertyChangedWithDoubleValueEventHandler? _withDouble;
            private PropertyChangedWithColorValueEventHandler? _withColor;
            private PropertyChangedWithVec2ValueEventHandler? _withVec2;
            private PropertyChangedEventHandler? _plain;

            public bool IsAttached => _withValue != null;

            public void Attach(ViewModel viewModel, Action<string?> route)
            {
                if (IsAttached)
                {
                    return;
                }

                _withValue = (s, e) => route(e.PropertyName);
                _withBool = (s, e) => route(e.PropertyName);
                _withInt = (s, e) => route(e.PropertyName);
                _withFloat = (s, e) => route(e.PropertyName);
                _withUInt = (s, e) => route(e.PropertyName);
                _withDouble = (s, e) => route(e.PropertyName);
                _withColor = (s, e) => route(e.PropertyName);
                _withVec2 = (s, e) => route(e.PropertyName);
                _plain = (s, e) => route(e?.PropertyName);
                viewModel.PropertyChangedWithValue += _withValue;
                viewModel.PropertyChangedWithBoolValue += _withBool;
                viewModel.PropertyChangedWithIntValue += _withInt;
                viewModel.PropertyChangedWithFloatValue += _withFloat;
                viewModel.PropertyChangedWithUIntValue += _withUInt;
                viewModel.PropertyChangedWithDoubleValue += _withDouble;
                viewModel.PropertyChangedWithColorValue += _withColor;
                viewModel.PropertyChangedWithVec2Value += _withVec2;
                viewModel.PropertyChanged += _plain;
            }

            public void Detach(ViewModel viewModel)
            {
                if (!IsAttached)
                {
                    return;
                }

                viewModel.PropertyChangedWithValue -= _withValue;
                viewModel.PropertyChangedWithBoolValue -= _withBool;
                viewModel.PropertyChangedWithIntValue -= _withInt;
                viewModel.PropertyChangedWithFloatValue -= _withFloat;
                viewModel.PropertyChangedWithUIntValue -= _withUInt;
                viewModel.PropertyChangedWithDoubleValue -= _withDouble;
                viewModel.PropertyChangedWithColorValue -= _withColor;
                viewModel.PropertyChangedWithVec2Value -= _withVec2;
                viewModel.PropertyChanged -= _plain;
                _withValue = null;
                _withBool = null;
                _withInt = null;
                _withFloat = null;
                _withUInt = null;
                _withDouble = null;
                _withColor = null;
                _withVec2 = null;
                _plain = null;
            }
        }

        private static readonly ConditionalWeakTable<ViewModel, Subscription> Subscriptions =
            new ConditionalWeakTable<ViewModel, Subscription>();

        internal static void SubscribeIfWanted(ViewModel dataSource)
        {
            if (PatchContext.Coordinator?.WantsPropertyChanges(dataSource) != true)
            {
                return;
            }

            Subscription subscription = Subscriptions.GetOrCreateValue(dataSource);
            if (subscription.IsAttached)
            {
                return; // already subscribed (movie reloaded on the same VM)
            }

            var childProperties = PatchContext.Coordinator?.GetChildSubscriptionProperties(dataSource);
            subscription.Attach(dataSource, propertyName => OnHostChanged(dataSource, childProperties, propertyName));

            // Children mutated in place fire events only on themselves — route those to the
            // host so its descriptor decides. Subscribe the children that already exist;
            // OnHostChanged picks up ones assigned later.
            if (childProperties != null)
            {
                foreach (string childProperty in childProperties)
                {
                    SubscribeChild(dataSource, childProperty);
                }
            }
        }

        /// <summary>
        /// Host event: if it names a child-holder slot, the (possibly brand-new) child gets
        /// subscribed before routing — hint items are often created per hint and would
        /// otherwise mutate unheard.
        /// </summary>
        private static void OnHostChanged(
            ViewModel host, System.Collections.Generic.IReadOnlyList<string>? childProperties, string? propertyName)
        {
            if (propertyName != null && childProperties != null)
            {
                for (int i = 0; i < childProperties.Count; i++)
                {
                    if (string.Equals(childProperties[i], propertyName, StringComparison.Ordinal))
                    {
                        SubscribeChild(host, propertyName);
                        break;
                    }
                }
            }

            Route(host, propertyName);
        }

        private static void SubscribeChild(ViewModel host, string childProperty)
        {
            if (!(Narration.ReflectionAccess.ReadProperty<object>(host, childProperty, PatchContext.Log)
                is ViewModel child))
            {
                return;
            }

            Subscription childSubscription = Subscriptions.GetOrCreateValue(child);
            if (childSubscription.IsAttached)
            {
                return;
            }

            childSubscription.Attach(child, propertyName => Route(host, propertyName));
            PatchContext.Log.Debug($"Child change events subscribed: {host.GetType().Name}.{childProperty} ({child.GetType().Name}).");
        }

        internal static void Unsubscribe(ViewModel? dataSource)
        {
            if (dataSource == null || !Subscriptions.TryGetValue(dataSource, out Subscription subscription))
            {
                return;
            }

            subscription.Detach(dataSource);
            Subscriptions.Remove(dataSource);
        }

        private static void Route(object? sender, string? propertyName)
        {
            try
            {
                PatchContext.Coordinator?.OnViewModelPropertyChanged(sender, propertyName);
            }
            catch (Exception exception)
            {
                PatchContext.Log.Error("Property-change routing failed.", exception);
            }
        }
    }

    /// <summary>
    /// The one universal ViewModel discovery point: every Gauntlet screen binds its ViewModel
    /// through GauntletLayer.LoadMovie(string, ViewModel) (verified in v1.4.7). One postfix
    /// here narrates any registered screen — no per-screen hooks anywhere. The movie it
    /// returns holds the screen's widgets, where a popup's button gets the record of a click
    /// (round 154, ClickRecord).
    /// </summary>
    [HarmonyPatch(typeof(GauntletLayer), "LoadMovie", typeof(string), typeof(ViewModel))]
    internal static class GauntletLayerLoadMoviePatch
    {
        private static void Postfix(GauntletLayer __instance, string movieName, ViewModel dataSource, GauntletMovieIdentifier __result)
        {
            try
            {
                // IsActive gates navigation while another screen covers this one; UIContext
                // goes null when the layer is finalized (including teardown paths that never
                // call ReleaseMovie — Options, GlobalLayers), which marks the context dead.
                // Both are queried live at input time, never cached, and so is the button
                // that a popup's click is left on.
                GauntletMovieIdentifier movie = __result;
                PatchContext.Coordinator?.OnMovieLoaded(
                    movieName,
                    dataSource,
                    isNavigationAvailable: () => __instance.IsActive,
                    isAlive: () => __instance.UIContext != null,
                    leaveClickOn: buttonId => ClickRecord.LeaveOnButton(movie, buttonId, PatchContext.Log));
                ViewModelChangeRouting.SubscribeIfWanted(dataSource);
                if (string.Equals(movieName, "EncyclopediaBar", StringComparison.Ordinal))
                {
                    // The search sessions focus the real search box under this layer.
                    PatchContext.SearchField?.SetBarLayer(__instance);
                }
            }
            catch (Exception exception)
            {
                PatchContext.Log.Error("LoadMovie postfix failed.", exception);
            }
        }
    }

    [HarmonyPatch(typeof(GauntletLayer), "ReleaseMovie")]
    internal static class GauntletLayerReleaseMoviePatch
    {
        private static void Postfix(GauntletMovieIdentifier identifier)
        {
            try
            {
                ViewModelChangeRouting.Unsubscribe(identifier?.DataSource);
                PatchContext.Coordinator?.OnMovieReleased(identifier?.DataSource);
            }
            catch (Exception exception)
            {
                PatchContext.Log.Error("ReleaseMovie postfix failed.", exception);
            }
        }
    }
}
