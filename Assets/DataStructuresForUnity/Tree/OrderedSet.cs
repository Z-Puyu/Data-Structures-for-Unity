using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace DataStructuresForUnity.Tree {
    public class OrderedSet<T> : ISet<T> where T : IComparable<T> {
        private sealed class Node {
            internal T Value { get; set; }
            internal Node Left { get; set; }
            internal Node Right { get; set; }
            internal bool IsRed { get; set; }
            internal bool IsBlack => !this.IsRed;

            public Node(T value) {
                this.Value = value;
                this.IsRed = true;
            }

            internal Node LeastChild() {
                Node min = this;
                while (min.Left is not null) {
                    min = min.Left;
                }

                return min;
            }

            internal Node GreatestChild() {
                Node max = this;
                while (max.Right is not null) {
                    max = max.Right;
                }

                return max;
            }

            internal void FlipColours() {
                this.IsRed = !this.IsRed;
                if (this.Left is not null) {
                    this.Left.IsRed = !this.Left.IsRed;
                }

                if (this.Right is not null) {
                    this.Right.IsRed = !this.Right.IsRed;
                }
            }

            internal Node RotateLeft() {
                Node x = this.Right;
                this.Right = x.Left;
                x.Left = this;
                x.IsRed = this.IsRed;
                this.IsRed = true;
                return x;
            }

            internal Node RotateRight() {
                Node x = this.Left;
                this.Left = x.Right;
                x.Right = this;
                x.IsRed = this.IsRed;
                this.IsRed = true;
                return x;
            }

            internal IEnumerable<T> InOrderTraversal() {
                if (this.Left is not null) {
                    foreach (T item in this.Left.InOrderTraversal()) {
                        yield return item;
                    }
                }

                yield return this.Value;
                if (this.Right is null) {
                    yield break;
                }
                
                foreach (T item in this.Right.InOrderTraversal()) {
                    yield return item;
                }
            }
        }

        private Node Root { get; set; }

        #region Set semantics

        public int Count { get; set; }
        public bool IsReadOnly => false;

        public bool Add(T item) {
            if (item == null) {
                throw new ArgumentNullException(nameof(item));
            }

            int oldCount = this.Count;
            this.Root = this.InsertAt(this.Root, item);
            if (this.Root is not null) {
                this.Root.IsRed = false;
            }

            return this.Count > oldCount;
        }

        void ICollection<T>.Add(T item) {
            if (item != null) {
                this.Add(item);
            }
        }

        public bool Remove(T item) {
            if (item == null || !this.Contains(item)) {
                return false;
            }

            if ((this.Root.Left?.IsBlack ?? true) && (this.Root.Right?.IsBlack ?? true)) {
                this.Root!.IsRed = true;
            }

            this.Root = this.DeleteFrom(this.Root, item);
            if (this.Root is not null) {
                this.Root.IsRed = false;
            }

            this.Count -= 1;
            return true;
        }

        public bool Contains(T item) {
            return item != null && contains(this.Root, item);

            bool contains(Node node, T value) {
                if (node == null) {
                    return false;
                }

                return value.CompareTo(node.Value) switch {
                    < 0 => contains(node.Left, value),
                    > 0 => contains(node.Right, value),
                    var _ => true
                };
            }
        }

        public void Clear() {
            this.Root = null;
            this.Count = 0;
        }

        public void CopyTo(T[] array, int arrayIndex) {
            if (array is null) {
                throw new ArgumentNullException(nameof(array));
            }

            if (arrayIndex < 0 || arrayIndex > array.Length) {
                throw new ArgumentOutOfRangeException(nameof(arrayIndex));
            }

            if (array.Length - arrayIndex < this.Count) {
                throw new ArgumentException("Not enough space in array");
            }

            foreach (T item in this) {
                array[arrayIndex] = item;
                arrayIndex += 1;
            }
        }

        public IEnumerator<T> GetEnumerator() {
            return this.Root is null
                    ? Enumerable.Empty<T>().GetEnumerator()
                    : this.Root.InOrderTraversal().GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() {
            return this.GetEnumerator();
        }

        public void ExceptWith(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (object.ReferenceEquals(other, this)) {
                this.Clear();
                return;
            }

            foreach (T item in other) {
                this.Remove(item);
            }
        }

        public void IntersectWith(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (object.ReferenceEquals(other, this) || this.Count == 0) {
                return;
            }

            HashSet<T> set = other.ToHashSet();
            foreach (T item in this.Where(item => !set.Contains(item))) {
                this.Remove(item);
            }
        }

        public bool IsProperSubsetOf(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (this.Count == 0) {
                return other.Any();
            }

            HashSet<T> set = other.ToHashSet();
            return this.Count < set.Count && this.All(set.Contains);
        }

        public bool IsProperSupersetOf(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (this.Count == 0) {
                return false;
            }

            HashSet<T> set = other.ToHashSet();
            return this.Count > set.Count && set.IsProperSubsetOf(this);
        }

        public bool IsSubsetOf(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (this.Count == 0) {
                return true;
            }

            HashSet<T> set = other.ToHashSet();
            return this.Count <= set.Count && this.All(set.Contains);
        }

        public bool IsSupersetOf(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (this.Count == 0) {
                return false;
            }

            HashSet<T> set = other.ToHashSet();
            return this.Count >= set.Count && set.IsSubsetOf(this);
        }

        public bool Overlaps(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            HashSet<T> set = other.ToHashSet();
            return this.Count != 0 && this.Any(set.Contains);
        }

        public bool SetEquals(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            HashSet<T> set = other.ToHashSet();
            return this.Count == set.Count && this.All(set.Contains);
        }

        public void SymmetricExceptWith(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            if (object.ReferenceEquals(other, this)) {
                this.Clear();
                return;
            }

            HashSet<T> set = other.ToHashSet();
            foreach (T item in set) {
                if (!this.Remove(item)) {
                    this.Add(item);
                }
            }
        }

        public void UnionWith(IEnumerable<T> other) {
            if (other == null) {
                throw new ArgumentNullException(nameof(other));
            }

            foreach (T item in other) {
                this.Add(item);
            }
        }

        #endregion

        #region TreeSet-like Navigation Methods

        /// <summary>
        /// Returns the smallest element strictly greater than the given element, or null if no such element exists.
        /// </summary>
        /// <param name="element">The element to find a successor for.</param>
        /// <returns>The smallest element greater than the given element, or null if none exists.</returns>
        public T StrictSuccessorOf(T element) {
            if (element == null) {
                throw new ArgumentNullException(nameof(element));
            }

            return higher(this.Root, element);

            T higher(Node node, T target) {
                if (node == null) {
                    return default;
                }

                return target.CompareTo(node.Value) switch {
                    >= 0 => higher(node.Right, target),
                    < 0 => higher(node.Left, target) ?? node.Value
                };
            }
        }

        /// <summary>
        /// Returns the largest element strictly smaller than the given element, or null if no such element exists.
        /// </summary>
        /// <param name="element">The element to find a predecessor for.</param>
        /// <returns>The largest element smaller than the given element, or null if none exists.</returns>
        public T StrictPredecessorOf(T element) {
            if (element == null) {
                throw new ArgumentNullException(nameof(element));
            }

            return lower(this.Root, element);

            T lower(Node node, T target) {
                if (node == null) {
                    return default;
                }

                return target.CompareTo(node.Value) switch {
                    <= 0 => lower(node.Left, target),
                    > 0 => lower(node.Right, target) ?? node.Value
                };
            }
        }

        /// <summary>
        /// Returns the smallest element greater than or equal to the given element, or null if no such element exists.
        /// </summary>
        /// <param name="element">The element to find a ceiling for.</param>
        /// <returns>The smallest element greater than or equal to the given element, or null if none exists.</returns>
        public T WeakSuccessorOf(T element) {
            if (element == null) {
                throw new ArgumentNullException(nameof(element));
            }

            return ceiling(this.Root, element);

            T ceiling(Node node, T target) {
                if (node == null) {
                    return default;
                }

                return target.CompareTo(node.Value) switch {
                    > 0 => ceiling(node.Right, target),
                    < 0 => ceiling(node.Left, target) ?? node.Value,
                    0 => node.Value
                };
            }
        }

        /// <summary>
        /// Returns the largest element smaller than or equal to the given element, or null if no such element exists.
        /// </summary>
        /// <param name="element">The element to find a floor for.</param>
        /// <returns>The largest element smaller than or equal to the given element, or null if none exists.</returns>
        public T WeakPredecessorOf(T element) {
            if (element == null) {
                throw new ArgumentNullException(nameof(element));
            }

            return floor(this.Root, element);

            T floor(Node node, T target) {
                if (node == null) {
                    return default;
                }

                return target.CompareTo(node.Value) switch {
                    < 0 => floor(node.Left, target),
                    > 0 => floor(node.Right, target) ?? node.Value,
                    0 => node.Value
                };
            }
        }

        /// <summary>
        /// Returns the first (smallest) element in the set, or default if the set is empty.
        /// </summary>
        /// <returns>The smallest element in the set, or default if empty.</returns>
        public T First() {
            if (this.Root is null) {
                return default;
            }

            Node min = this.Root.LeastChild();
            return min is not null ? min.Value : default;
        }

        /// <summary>
        /// Returns the last (largest) element in the set, or default if the set is empty.
        /// </summary>
        /// <returns>The largest element in the set, or default if empty.</returns>
        public T Last() {
            if (this.Root is null) {
                return default;
            }

            Node max = this.Root.GreatestChild();
            return max is not null ? max.Value : default;
        }

        /// <summary>
        /// Removes and returns the first (smallest) element in the set, or default if the set is empty.
        /// </summary>
        /// <returns>The smallest element which was removed, or default if empty.</returns>
        public T PollFirst() {
            T first = this.First();
            if (first is not null) {
                this.Remove(first);
            }

            return first;
        }

        /// <summary>
        /// Removes and returns the last (largest) element in the set, or default if the set is empty.
        /// </summary>
        /// <returns>The largest element which was removed, or default if empty.</returns>
        public T PollLast() {
            T last = this.Last();
            if (last is not null) {
                this.Remove(last);
            }

            return last;
        }

        #endregion

        #region Red-Black Tree Implementation

        private Node InsertAt(Node node, T value) {
            if (node is null) {
                this.Count += 1;
                return new Node(value);
            }

            switch (value.CompareTo(node.Value)) {
                case < 0:
                    node.Left = this.InsertAt(node.Left, value);
                    break;
                case > 0:
                    node.Right = this.InsertAt(node.Right, value);
                    break;
                default:
                    return node; // No duplicates
            }

            // Red-Black tree balancing
            if ((node.Right?.IsRed ?? false) && (node.Left?.IsBlack ?? true)) {
                node = node.RotateLeft();
            }

            if ((node.Left?.IsRed ?? false) && (node.Left?.Left?.IsRed ?? false)) {
                node = node.RotateRight();
            }

            if ((node.Left?.IsRed ?? false) && (node.Right?.IsRed ?? false)) {
                node.FlipColours();
            }

            return node;
        }

        private Node DeleteFrom(Node node, T value) {
            if (node is null) {
                return null;
            }

            if (value.CompareTo(node.Value) < 0) {
                if ((node.Left?.IsBlack ?? true) && (node.Left?.Left?.IsBlack ?? true)) {
                    node = OrderedSet<T>.MoveRedLeft(node);
                }

                node.Left = this.DeleteFrom(node.Left, value);
            } else {
                if (node.Left?.IsRed ?? false) {
                    node = node.RotateRight();
                }

                if (value.CompareTo(node.Value) == 0 && node.Right is null) {
                    return null;
                }

                if ((node.Right?.IsBlack ?? true) && (node.Right?.Left?.IsBlack ?? true)) {
                    node = OrderedSet<T>.MoveRedRight(node);
                }

                if (value.CompareTo(node.Value) == 0) {
                    Node min = node.Right.LeastChild();
                    node.Value = min.Value;
                    node.Right = OrderedSet<T>.DeleteMin(node.Right);
                } else {
                    node.Right = this.DeleteFrom(node.Right, value);
                }
            }

            return OrderedSet<T>.Balance(node);
        }

        private static Node MoveRedLeft(Node node) {
            node.FlipColours();
            if (node.Right?.Left?.IsBlack ?? true) {
                return node;
            }

            node.Right = node.Right.RotateRight();
            node = node.RotateLeft();
            node.FlipColours();

            return node;
        }

        private static Node MoveRedRight(Node node) {
            node.FlipColours();
            if (node.Left?.Left?.IsBlack ?? true) {
                return node;
            }

            node = node.RotateRight();
            node.FlipColours();
            return node;
        }

        private static Node Balance(Node node) {
            if (node is null) {
                return null;
            }

            if (node.Right?.IsRed ?? false) {
                node = node.RotateLeft();
            }

            if ((node.Left?.IsRed ?? false) && (node.Left?.Left?.IsRed ?? false)) {
                node = node.RotateRight();
            }

            if ((node.Left?.IsRed ?? false) && (node.Right?.IsRed ?? false)) {
                node.FlipColours();
            }

            return node;
        }

        private static Node DeleteMin(Node node) {
            if (node.Left is null) {
                return null;
            }

            if ((node.Left?.IsBlack ?? true) && (node.Left?.Left?.IsBlack ?? true)) {
                node = OrderedSet<T>.MoveRedLeft(node);
            }

            node.Left = OrderedSet<T>.DeleteMin(node.Left);
            return OrderedSet<T>.Balance(node);
        }

        #endregion
    }
}
