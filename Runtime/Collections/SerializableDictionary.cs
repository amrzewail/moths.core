using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Plastic.Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Moths.Collections
{
    internal static class SerializableDictionary
    {
        internal static HashSet<object> DidInitialize;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            DidInitialize = new();
        }
    }

    [System.Serializable]
    public class SerializableDictionary<TKey, TValue>
    {
        [System.Serializable]
        public class KeyValuePair : IEquatable<KeyValuePair>
        {
            public TKey key;
            public TValue value;

            public TKey Key { get => key; set => key = value; }
            public TValue Value { get => value; set => this.value = value; }

            public KeyValuePair(TKey key, TValue value)
            {
                this.key = key;
                this.value = value;
            }

            public override int GetHashCode()
            {
                return key.GetHashCode();
            }

            public bool Equals(KeyValuePair other)
            {
                return key.Equals(other.key);
            }

            public override bool Equals(object obj)
            {
                return obj is KeyValuePair other && Equals(other);
            }
        }

        [SerializeField] List<KeyValuePair> _pairs;

        private Dictionary<TKey, KeyValuePair> _dictionary = new();

        public TValue this[TKey key]
        {
            get
            {
                SyncDictionaryWithPairs(); 
                return _dictionary[key].value;
            }
            set
            {
                if (!_dictionary.ContainsKey(key))
                {
                    var pair = new KeyValuePair(key, value);
                    _pairs.Add(pair);
                    _dictionary[key] = pair;
                    return;
                }
                SyncDictionaryWithPairs();
                _dictionary[key].value = value;
            }
        }

        public void Remove(TKey key)
        {
            SyncDictionaryWithPairs();
            if (_dictionary.TryGetValue(key, out var pair))
            {
                _pairs.Remove(pair);
                _dictionary.Remove(key);
            }
        }

        public void Clear()
        {
            if (_pairs == null) _pairs = new();
            if (_dictionary == null) _dictionary = new();
            _pairs.Clear();
            _dictionary.Clear();
        }

        public bool ContainsKey(TKey key)
        {
            SyncDictionaryWithPairs();
            return _dictionary.ContainsKey(key);
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            SyncDictionaryWithPairs();
            value = default;
            if (_dictionary.TryGetValue(key, out KeyValuePair pair))
            {
                value = pair.value;
                return true;
            }
            return false;
        }

        [Obsolete]
        public void UpdatePairsForSerialization()
        {
            //_pairs.Clear();
            //foreach (var pair in _dictionary) _pairs.Add(new() { key = pair.Key, value = pair });
        }

        public void SyncDictionaryWithPairs(bool forceSync = false)
        {
            if (Application.isPlaying && !forceSync)
            {
                if (SerializableDictionary.DidInitialize.Contains(this)) return;

                SerializableDictionary.DidInitialize.Add(this);
            }

            if (_pairs == null) _pairs = new();

            if (forceSync) _dictionary.Clear();

            foreach (var pair in _pairs) _dictionary[pair.key] = pair;
        }


        // --- ENUMERATOR IMPLEMENTATION START ---

        // Duck-typed struct enumerator for zero-allocation foreach loops
        public Enumerator GetEnumerator()
        {
            SyncDictionaryWithPairs();
            return new Enumerator(_dictionary);
        }

        public struct Enumerator : IEnumerator<KeyValuePair>
        {
            private Dictionary<TKey, KeyValuePair>.Enumerator _enumerator;

            internal Enumerator(Dictionary<TKey, KeyValuePair> dictionary)
            {
                _enumerator = dictionary.GetEnumerator();
            }

            // Convert standard System.Collections.Generic.KeyValuePair to your custom KeyValuePair
            public KeyValuePair Current
            {
                get
                {
                    var current = _enumerator.Current;
                    return current.Value;
                }
            }

            object IEnumerator.Current => Current;

            public bool MoveNext() => _enumerator.MoveNext();

            public void Reset() => ((IEnumerator)_enumerator).Reset();

            public void Dispose() => _enumerator.Dispose();
        }

        // --- ENUMERATOR IMPLEMENTATION END ---
    }
}