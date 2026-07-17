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
        private sealed class Subscription
        {
            public PropertyChangedWithValueEventHandler? WithValueHandler;
            public PropertyChangedEventHandler? PlainHandler;
        }

        private static readonly ConditionalWeakTable<ViewModel, Subscription> Subscriptions =
            new ConditionalWeakTable<ViewModel, Subscription>();

        internal static void SubscribeIfWanted(ViewModel dataSource)
        {
            if (SubModule.Coordinator?.WantsPropertyChanges(dataSource) != true)
            {
                return;
            }

            Subscription subscription = Subscriptions.GetOrCreateValue(dataSource);
            if (subscription.WithValueHandler != null)
            {
                return; // already subscribed (movie reloaded on the same VM)
            }

            var childProperties = SubModule.Coordinator?.GetChildSubscriptionProperties(dataSource);
            subscription.WithValueHandler = (sender, args) =>
            {
                OnHostChanged(dataSource, childProperties, args.PropertyName);
            };
            subscription.PlainHandler = (sender, args) =>
            {
                OnHostChanged(dataSource, childProperties, args?.PropertyName);
            };
            dataSource.PropertyChangedWithValue += subscription.WithValueHandler;
            dataSource.PropertyChanged += subscription.PlainHandler;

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
            if (!(Narration.ReflectionAccess.ReadProperty<object>(host, childProperty, SubModule.Log)
                is ViewModel child))
            {
                return;
            }

            Subscription childSubscription = Subscriptions.GetOrCreateValue(child);
            if (childSubscription.WithValueHandler != null)
            {
                return;
            }

            childSubscription.WithValueHandler = (sender, args) => Route(host, args.PropertyName);
            childSubscription.PlainHandler = (sender, args) => Route(host, args?.PropertyName);
            child.PropertyChangedWithValue += childSubscription.WithValueHandler;
            child.PropertyChanged += childSubscription.PlainHandler;
            SubModule.Log.Debug($"Child change events subscribed: {host.GetType().Name}.{childProperty} ({child.GetType().Name}).");
        }

        internal static void Unsubscribe(ViewModel? dataSource)
        {
            if (dataSource == null || !Subscriptions.TryGetValue(dataSource, out Subscription subscription))
            {
                return;
            }

            if (subscription.WithValueHandler != null)
            {
                dataSource.PropertyChangedWithValue -= subscription.WithValueHandler;
                subscription.WithValueHandler = null;
            }

            if (subscription.PlainHandler != null)
            {
                dataSource.PropertyChanged -= subscription.PlainHandler;
                subscription.PlainHandler = null;
            }

            Subscriptions.Remove(dataSource);
        }

        private static void Route(object? sender, string? propertyName)
        {
            try
            {
                SubModule.Coordinator?.OnViewModelPropertyChanged(sender, propertyName);
            }
            catch (Exception exception)
            {
                SubModule.Log.Error("Property-change routing failed.", exception);
            }
        }
    }

    /// <summary>
    /// The one universal ViewModel discovery point: every Gauntlet screen binds its ViewModel
    /// through GauntletLayer.LoadMovie(string, ViewModel) (verified in v1.4.7). One postfix
    /// here narrates any registered screen — no per-screen hooks anywhere.
    /// </summary>
    [HarmonyPatch(typeof(GauntletLayer), "LoadMovie", typeof(string), typeof(ViewModel))]
    internal static class GauntletLayerLoadMoviePatch
    {
        private static void Postfix(GauntletLayer __instance, string movieName, ViewModel dataSource)
        {
            try
            {
                // IsActive gates navigation while another screen covers this one; UIContext
                // goes null when the layer is finalized (including teardown paths that never
                // call ReleaseMovie — Options, GlobalLayers), which marks the context dead.
                // Both are queried live at input time, never cached.
                SubModule.Coordinator?.OnMovieLoaded(
                    movieName,
                    dataSource,
                    isNavigationAvailable: () => __instance.IsActive,
                    isAlive: () => __instance.UIContext != null);
                ViewModelChangeRouting.SubscribeIfWanted(dataSource);
            }
            catch (Exception exception)
            {
                SubModule.Log.Error("LoadMovie postfix failed.", exception);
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
                SubModule.Coordinator?.OnMovieReleased(identifier?.DataSource);
            }
            catch (Exception exception)
            {
                SubModule.Log.Error("ReleaseMovie postfix failed.", exception);
            }
        }
    }
}
