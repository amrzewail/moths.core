using UnityEngine;
using Object = UnityEngine.Object;

namespace Moths.Serialization
{
    [System.Serializable]
    public struct InterfaceComponent<T> where T : class
    {
        [SerializeField] private Object _object;

        private T _interface;

        public Object Object => _object;
        public T Value => _interface != null ? _interface : _object as T;

        public InterfaceComponent(Object obj)
        {
            _interface = obj as T;
            _object = obj;
        }

        public InterfaceComponent(T @interface)
        {
            _interface = @interface;
            _object = null;
        }

        public bool IsValid => (_interface != null || _object) && Value != null;

        public static implicit operator InterfaceComponent<T>(Object obj)
        {
            return new InterfaceComponent<T>(obj);
        }

        public static implicit operator bool(InterfaceComponent<T> obj) => obj.IsValid;
    }
}