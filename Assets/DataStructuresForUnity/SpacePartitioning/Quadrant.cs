using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DataStructuresForUnity.SpacePartitioning {
    internal sealed class Quadrant<T> : IDictionary<Vector2, T> {
        private Vector2 Centre { get; }
        private float Extent { get; }
        private Rect Bounds { get; }
        
        private Quadrant<T>[] Children { get; }
        private Dictionary<Vector2, T> Points { get; }

        private int MaxBucketSize { get; }
        private float MinRectSize { get; }

        private bool IsLeaf => this.Children.All(child => child == null);

        public int Count => this.IsLeaf
                ? this.Points.Count
                : this.Children.Sum(quadrant => quadrant.Count);

        public bool IsReadOnly => false;

        public T this[Vector2 key] {
            get => this.TryGetValue(key, out T value) ? value : throw new KeyNotFoundException();
            set => this.Add(key, value);
        }

        public ICollection<Vector2> Keys => this.IsLeaf
                ? this.Points.Keys
                : this.Children.SelectMany(child => child.Keys).ToArray();

        public ICollection<T> Values => this.IsLeaf
                ? this.Points.Values
                : this.Children.SelectMany(child => child.Values).ToArray();

        public Quadrant(Vector2 centre, float extent, int maxBucketSize, float minRectSize) {
            this.Centre = centre;
            this.Extent = extent;
            Vector2 anchor = centre - new Vector2(extent, extent);
            Vector2 size = new Vector2(extent * 2, extent * 2);
            this.Bounds = new Rect(anchor, size);
            this.MaxBucketSize = maxBucketSize;
            this.MinRectSize = minRectSize;
            this.Children = new Quadrant<T>[4];
            this.Points = new Dictionary<Vector2, T>();
        }

        private bool Surrounds(Vector2 point) {
            return point.x >= this.Centre.x - this.Extent && point.x <= this.Centre.x + this.Extent &&
                   point.y >= this.Centre.y - this.Extent && point.y <= this.Centre.y + this.Extent;
        }

        private bool Intersects(Rect rect) {
            return this.Bounds.Overlaps(rect);
        }

        internal bool Insert(Vector2 point, T data) {
            if (this.ContainsKey(point)) {
                return false;
            }

            if (!this.IsLeaf) {
                for (int i = 0; i < 4; i += 1) {
                    if (this.Children[i].Insert(point, data)) {
                        return true;
                    }
                }

                return false;
            }

            this.Points.Add(point, data);
            if (this.Points.Count <= this.MaxBucketSize || !(this.Extent * 2 > this.MinRectSize)) {
                return true;
            }

            this.Subdivide();
            IEnumerable<KeyValuePair<Vector2, T>> points = this.Points.AsEnumerable();
            foreach ((Vector2 p, T t) in points) {
                bool inserted = false;
                for (int i = 0; i < 4; i += 1) {
                    if (!this.Children[i].Insert(p, t)) {
                        continue;
                    }

                    inserted = true;
                    break;
                }

                if (inserted) {
                    continue;
                }

                // This shouldn't happen if subdivision is correct
                Debug.LogError("Failed to redistribute point after subdivision!");
                this.Points.Add(p, t); // Keep it in parent as fallback
            }

            return true;
        }


        private void Subdivide() {
            if (!this.IsLeaf) {
                Debug.LogError("Try to subdivide a non-leaf quadrant!");
                return;
            }

            float halfExtent = this.Extent / 2;

            // Create four child quadrants: NW, NE, SW, SE
            Vector2 nwCentre = new Vector2(this.Centre.x - halfExtent, this.Centre.y + halfExtent);
            this.Children[0] =
                    new Quadrant<T>(nwCentre, halfExtent, this.MaxBucketSize, this.MinRectSize);
            Vector2 neCentre = new Vector2(this.Centre.x + halfExtent, this.Centre.y + halfExtent);
            this.Children[1] =
                    new Quadrant<T>(neCentre, halfExtent, this.MaxBucketSize, this.MinRectSize);
            Vector2 swCentre = new Vector2(this.Centre.x - halfExtent, this.Centre.y - halfExtent);
            this.Children[2] =
                    new Quadrant<T>(swCentre, halfExtent, this.MaxBucketSize, this.MinRectSize);
            Vector2 seCentre = new Vector2(this.Centre.x + halfExtent, this.Centre.y - halfExtent);
            this.Children[3] =
                    new Quadrant<T>(seCentre, halfExtent, this.MaxBucketSize, this.MinRectSize);
        }

        internal Dictionary<Vector2, T> CollectPointsIn(Rect bounds) {
            if (!this.Intersects(bounds)) {
                return new Dictionary<Vector2, T>();
            }

            if (this.IsLeaf) {
                return this.Points.Where(entry => bounds.Contains(entry.Key))
                           .ToDictionary(entry => entry.Key, entry => entry.Value);
            }

            return this.Children.SelectMany(child => child.CollectPointsIn(bounds))
                       .ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        internal bool FindNearest(
            Vector2 position, out (Vector2, T) nearest, float maxDistance = float.MaxValue
        ) {
            float left = position.x - maxDistance;
            float top = position.y + maxDistance;
            Vector2 size = new Vector2(maxDistance * 2, maxDistance * 2);
            Rect range = new Rect(new Vector2(left, top), size);
            Dictionary<Vector2, T> candidates = this.CollectPointsIn(range);
            if (candidates.Count == 0) {
                nearest = default;
                return false;
            }

            float minDist = float.PositiveInfinity;
            KeyValuePair<Vector2, T> first = candidates.First();
            nearest = (first.Key, first.Value);
            foreach ((Vector2 point, T data) in this.CollectPointsIn(range)) {
                float dist = Vector2.Distance(point, position);
                if (dist >= minDist) {
                    continue;
                }

                nearest = (point, data);
                minDist = dist;
            }

            return true;
        }

        public bool Remove(Vector2 point) {
            if (this.IsLeaf) {
                if (this.Points.Remove(point)) {
                    return true;
                }

                return this.FindNearest(point, out (Vector2 point, T _) nearest, 0.0001f) &&
                       this.Points.Remove(nearest.point);
            }

            if (!this.Children.Any(quadrant => quadrant.Remove(point))) {
                return false;
            }

            this.TryMerge();
            return true;
        }

        private void TryMerge() {
            if (this.IsLeaf) {
                return;
            }

            int size = 0;
            foreach (Quadrant<T> quadrant in this.Children) {
                if (!quadrant.IsLeaf) {
                    return;
                }

                size += quadrant.Points.Count;
            }

            if (size > this.MaxBucketSize) {
                return;
            }

            this.Points.Clear();
            for (int i = 0; i < this.Children.Length; i += 1) {
                foreach ((Vector2 point, T data) in this.Children[i].Points) {
                    this.Points.Add(point, data);
                    this.Children[i] = null;
                }
            }
        }

        public void Add(KeyValuePair<Vector2, T> item) {
            this.Add(item.Key, item.Value);
        }

        public void Clear() {
            this.Points.Clear();
            if (this.IsLeaf) {
                return;
            }

            for (int i = 0; i < this.Children.Length; i += 1) {
                this.Children[i].Clear();
                this.Children[i] = null;
            }
        }

        public bool Contains(KeyValuePair<Vector2, T> item) {
            return this.TryGetValue(item.Key, out T data) && data.Equals(item.Value);
        }

        public void CopyTo(KeyValuePair<Vector2, T>[] array, int arrayIndex) {
            if (this.IsLeaf) {
                this.Points.ToArray().CopyTo(array, arrayIndex);
            }

            this.Children.SelectMany(child => child).ToArray().CopyTo(array, arrayIndex);
        }

        public bool Remove(KeyValuePair<Vector2, T> item) {
            return this.TryGetValue(item.Key, out T data) &&
                   data.Equals(item.Value) && this.Remove(item.Key);
        }

        public IEnumerator<KeyValuePair<Vector2, T>> GetEnumerator() {
            return this.IsLeaf
                    ? this.Points.GetEnumerator()
                    : this.Children.SelectMany(child => child.Points).GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() {
            return this.GetEnumerator();
        }

        public void Add(Vector2 key, T value) {
            this.Insert(key, value);
        }

        public bool ContainsKey(Vector2 key) {
            if (!this.Surrounds(key)) {
                return false;
            }

            if (!this.IsLeaf) {
                return this.Children.Any(quadrant => quadrant.ContainsKey(key));
            }

            if (this.Points.ContainsKey(key)) {
                return true;
            }

            if (this.FindNearest(key, out (Vector2 point, T _) nearest, 0.0001f)) {
                return Mathf.Approximately(nearest.point.x, key.x) &&
                       Mathf.Approximately(nearest.point.y, key.y);
            }

            return false;
        }

        public bool TryGetValue(Vector2 key, out T value) {
            if (!this.Surrounds(key)) {
                value = default;
                return false;
            }

            if (!this.IsLeaf) {
                foreach (Quadrant<T> quadrant in this.Children) {
                    if (quadrant.TryGetValue(key, out value)) {
                        return true;
                    }
                }

                value = default;
                return false;
            }

            if (this.Points.TryGetValue(key, out value)) {
                return true;
            }

            if (this.FindNearest(key, out (Vector2 point, T value) nearest, 0.0001f)) {
                value = nearest.value;
                return Mathf.Approximately(nearest.point.x, key.x) &&
                       Mathf.Approximately(nearest.point.y, key.y);
            }

            value = default;
            return false;
        }
    }
}
