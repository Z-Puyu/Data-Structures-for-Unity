using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace DataStructuresForUnity.Tree {
    public sealed class OrderStatisticsTree<T> : ICollection<T> where T : IComparable<T> {
        private sealed class Node {
            internal T Value { get; set; }
            internal Node Left { get; set; }
            internal Node Right { get; set; }
            internal int Size { get; set; }
            internal int Count { get; set; }
            internal bool IsRed { get; set; }
            internal bool IsBlack => !this.IsRed;

            public Node(T value) {
                this.Value = value;
                this.Size = 1;
                this.Count = 1;
                this.IsRed = true;
            }

            internal Node LeastChild() {
                Node min = this;
                while (min.Left is not null) {
                    min = min.Left;
                }

                return min;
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
                x.Size = this.Size;
                this.Size = (this.Left?.Size ?? 0) + this.Count + (this.Right?.Size ?? 0);
                return x;
            }

            internal Node RotateRight() {
                Node x = this.Left;
                this.Left = x.Right;
                x.Right = this;
                x.IsRed = this.IsRed;
                this.IsRed = true;
                x.Size = this.Size;
                this.Size = (this.Left?.Size ?? 0) + this.Count + (this.Right?.Size ?? 0);
                return x;
            }
            
            internal IEnumerable<T> InOrderTraversal() {
                if (this.Left is not null) {
                    foreach (T item in this.Left.InOrderTraversal()) {
                        yield return item;
                    }
                }
            
                for (int i = 0; i < this.Count; i += 1) {
                    yield return this.Value;
                }

                if (this.Right is not null) {
                    foreach (T item in this.Right.InOrderTraversal()) {
                        yield return item;
                    }
                }
            }
        }

        private Node Root { get; set; }

        #region Collection semantics

        public int Count => this.Root?.Size ?? 0;
        public bool IsReadOnly => false;

        public void Add(T item) {
            if (item == null) {
                return;
            }

            this.Root = this.InsertAt(this.Root, item);
            if (this.Root is not null) {
                this.Root.IsRed = false;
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

            return true;
        }

        public bool Contains(T item) {
            return contains(this.Root, item);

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

        #endregion

        #region Order Statistics Methods

        /// <summary>
        /// Selects the k-th smallest element in the order statistics tree (0-based index).
        /// </summary>
        /// <param name="k">The 0-based index of the element to be retrieved,
        /// where k must be within the bounds of the collection size.</param>
        /// <returns>The k-th smallest element in the tree.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the specified index k is less than 0
        /// or greater than or equal to the number of elements in the tree.</exception>
        public T Select(int k) {
            if (k < 0 || k >= this.Count) {
                throw new ArgumentOutOfRangeException(nameof(k));
            }

            return select(this.Root, k);

            T select(Node node, int rank) {
                if (node == null) {
                    throw new InvalidOperationException();
                }

                int leftSize = node.Left?.Size ?? 0;
                if (rank < leftSize) {
                    return select(node.Left, rank);
                }

                return rank >= leftSize + node.Count ? select(node.Right, rank - leftSize - node.Count) : node.Value;
            }
        }

        /// <summary>
        /// Determines the rank of a specified element in the order statistics tree.
        /// The rank represents the number of elements in the tree that are less than the specified value.
        /// </summary>
        /// <param name="value">The value whose rank is to be determined. The value must be comparable
        /// to the elements in the tree.</param>
        /// <returns>The 0-based rank of the specified value in the tree.</returns>
        public int Rank(T value) {
            if (value == null) {
                throw new ArgumentNullException(nameof(value));
            }
            
            return rank(this.Root);

            int rank(Node node) {
                if (node == null) {
                    return 0;
                }

                return value.CompareTo(node.Value) switch {
                    < 0 => rank(node.Left),
                    > 0 => (node.Left?.Size ?? 0) + node.Count + rank(node.Right),
                    var _ => node.Left?.Size ?? 0
                };
            }
        }

        /// <summary>
        /// Inserts a new value into the red-black tree at the appropriate position,
        /// maintaining order statistics and balancing the tree.
        /// If the value already exists, increments its count to allow duplicates.
        /// </summary>
        /// <param name="node">The root of the subtree into which the value is inserted.</param>
        /// <param name="value">The value to be inserted into the tree.</param>
        /// <returns>The updated root node after the insertion and necessary balancing operations.</returns>
        private Node InsertAt(Node node, T value) {
            if (node is null) {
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
                    node.Count += 1; // Allow duplicates by incrementing count
                    node.Size += 1;
                    return node;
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

            node.Size = (node.Left?.Size ?? 0) + node.Count + (node.Right?.Size ?? 0);
            return node;
        }

        private Node DeleteFrom(Node node, T value) {
            if (node is null) {
                return null;
            }
            
            if (value.CompareTo(node.Value) < 0) {
                if ((node.Left?.IsBlack ?? true) && (node.Left?.Left?.IsBlack ?? true)) {
                    node = OrderStatisticsTree<T>.MoveRedLeft(node);
                }

                node.Left = this.DeleteFrom(node.Left, value);
            } else {
                if (node.Left?.IsRed ?? false) {
                    node = node.RotateRight();
                }

                if (value.CompareTo(node.Value) == 0 && node.Right is null) {
                    if (node.Count <= 1) {
                        return null;
                    }

                    node.Count -= 1;
                    node.Size -= 1;
                    return node;
                }

                if ((node.Right?.IsBlack ?? true) && (node.Right?.Left?.IsBlack ?? true)) {
                    node = OrderStatisticsTree<T>.MoveRedRight(node);
                }

                if (value.CompareTo(node.Value) == 0) {
                    if (node.Count > 1) {
                        node.Count -= 1;
                        node.Size = (node.Left?.Size ?? 0) + node.Count + (node.Right?.Size ?? 0);
                        return node;
                    }

                    if (node.Right is null) {
                        return OrderStatisticsTree<T>.Balance(node);
                    }

                    Node min = node.Right.LeastChild();
                    node.Value = min.Value;
                    node.Count = min.Count;
                    node.Right = OrderStatisticsTree<T>.DeleteMin(node.Right);
                } else {
                    node.Right = this.DeleteFrom(node.Right, value);
                }
            }

            return OrderStatisticsTree<T>.Balance(node);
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

            node.Size = node.Count + (node.Left?.Size ?? 0) + (node.Right?.Size ?? 0);
            return node;
        }

        private static Node DeleteMin(Node node) {
            if (node.Left is null) {
                return null;
            }

            if ((node.Left?.IsBlack ?? true) && (node.Left?.Left?.IsBlack ?? true)) {
                node = OrderStatisticsTree<T>.MoveRedLeft(node);
            }

            node.Left = OrderStatisticsTree<T>.DeleteMin(node.Left);
            return OrderStatisticsTree<T>.Balance(node);
        }

        #endregion
    }
}
