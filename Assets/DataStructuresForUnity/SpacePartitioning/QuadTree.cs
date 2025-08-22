using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DataStructuresForUnity.SpacePartitioning {
    public sealed class QuadTree<T> : IDictionary<Vector2, T> {
        private Quadrant<T> Root { get; }

        public QuadTree(int maxBucketSize, float minRectSize) {
            this.Root = new Quadrant<T>(Vector2.zero, float.MaxValue, maxBucketSize, minRectSize);
        }
        
        public Dictionary<Vector2, T> CollectPointsIn(Rect bounds) {
            return this.Root.CollectPointsIn(bounds);
        }

        public bool FindNearest(
            Vector2 position, out (Vector2, T) nearest, float maxDistance = float.MaxValue
        ) {
            return this.Root.FindNearest(position, out nearest, maxDistance);
        }
        
        public bool Insert(Vector2 position, T value) {
            return this.Root.Insert(position, value);
        }

        public IEnumerator<KeyValuePair<Vector2, T>> GetEnumerator() {
            return this.Root.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() {
            return this.GetEnumerator();
        }

        public void Add(KeyValuePair<Vector2, T> item) {
            this.Root.Add(item);
        }

        public void Clear() {
            this.Root.Clear();
        }

        public bool Contains(KeyValuePair<Vector2, T> item) {
            return this.Root.Contains(item);
        }

        public void CopyTo(KeyValuePair<Vector2, T>[] array, int arrayIndex) {
            this.Root.CopyTo(array, arrayIndex);
        }

        public bool Remove(KeyValuePair<Vector2, T> item) {
            return this.Root.Remove(item);
        }

        public int Count => this.Root.Count;
        public bool IsReadOnly => false;

        public void Add(Vector2 key, T value) {
            this.Root.Add(key, value);
        }

        public bool ContainsKey(Vector2 key) {
            return this.Root.ContainsKey(key);
        }

        public bool Remove(Vector2 key) {
            return this.Root.Remove(key);
        }

        public bool TryGetValue(Vector2 key, out T value) {
            return this.Root.TryGetValue(key, out value);
        }

        public T this[Vector2 key] { get => this.Root[key]; set => this.Root[key] = value; }
        public ICollection<Vector2> Keys => this.Root.Keys;
        public ICollection<T> Values => this.Root.Values;
    }
}
