using System;
using System.Collections.Generic;
using System.Linq;

namespace DataStructuresForUnity.Tree {
    public static class TreeExtensions {
        public static T StrictSuccessorOf<T>(this SortedSet<T> set, T key) where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            return set.GetViewBetween(key, set.Max).SkipWhile(x => set.Comparer.Compare(x, key) == 0).FirstOrDefault();
        }

        public static bool HasStrictSuccessorOf<T>(this SortedSet<T> set, T key, out T successor)
                where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            T[] view = set.GetViewBetween(key, set.Max).SkipWhile(x => set.Comparer.Compare(x, key) == 0).ToArray();
            successor = view.FirstOrDefault();
            return view.Any();
        }

        public static T StrictPredecessorOf<T>(this SortedSet<T> set, T key) where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            T[] view = set.GetViewBetween(set.Min, key).ToArray();
            for (int i = view.Length - 1; i >= 0; i -= 1) {
                if (set.Comparer.Compare(view[i], key) < 0) {
                    return view[i];
                }
            }

            return default;
        }

        public static bool HasStrictPredecessorOf<T>(this SortedSet<T> set, T key, out T predecessor)
                where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            T[] view = set.GetViewBetween(set.Min, key).ToArray();
            for (int i = view.Length - 1; i >= 0; i -= 1) {
                if (set.Comparer.Compare(view[i], key) >= 0) {
                    continue;
                }

                predecessor = view[i];
                return true;
            }

            predecessor = default;
            return false;
        }

        public static T WeakSuccessorOf<T>(this SortedSet<T> set, T key) where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            return set.GetViewBetween(key, set.Max).FirstOrDefault();
        }

        public static bool HasWeakSuccessorOf<T>(this SortedSet<T> set, T key, out T successor)
                where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            T[] view = set.GetViewBetween(key, set.Max).ToArray();
            successor = view.FirstOrDefault();
            return view.Any();
        }

        public static T WeakPredecessorOf<T>(this SortedSet<T> set, T key) where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            return set.GetViewBetween(set.Min, key).LastOrDefault();
        }

        public static bool HasWeakPredecessorOf<T>(this SortedSet<T> set, T key, out T predecessor)
                where T : IComparable<T> {
            if (key == null) {
                throw new ArgumentNullException(nameof(key));
            }

            T[] view = set.GetViewBetween(set.Min, key).ToArray();
            predecessor = view.LastOrDefault();
            return view.Any();
        }
    }
}
