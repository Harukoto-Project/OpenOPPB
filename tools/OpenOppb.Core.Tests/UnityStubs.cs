using System;
using System.Collections.Generic;
using System.Linq;

namespace VRC.SDKBase
{
    public interface IEditorOnly { }
}

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DisallowMultipleComponent : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AddComponentMenu : Attribute
    {
        public AddComponentMenu(string menuName) { }
    }

    public struct Vector3
    {
        public static Vector3 one => new Vector3();
    }

    public class Object
    {
        public static void DestroyImmediate(Object target)
        {
            (target as Component)?.gameObject.RemoveComponent((Component)target);
        }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public bool enabled { get; set; } = true;
    }

    public class MonoBehaviour : Component { }

    public sealed class GameObject : Object
    {
        readonly List<Component> _components = new List<Component>();
        public readonly Transform transform;
        public string name;
        public bool activeSelf = true;

        public GameObject(string name)
        {
            this.name = name;
            transform = new Transform(this);
        }

        public T AddComponent<T>()
            where T : Component, new()
        {
            var component = new T { gameObject = this };
            _components.Add(component);
            return component;
        }

        internal void RemoveComponent(Component component) => _components.Remove(component);

        public T[] GetComponentsInChildren<T>(bool includeInactive)
            where T : Component =>
            Descendants(includeInactive).SelectMany(item => item._components).OfType<T>().ToArray();

        IEnumerable<GameObject> Descendants(bool includeInactive)
        {
            if (!includeInactive && !activeSelf)
                yield break;
            yield return this;
            foreach (var child in transform.children)
            foreach (var descendant in child.gameObject.Descendants(includeInactive))
                yield return descendant;
        }

        public GameObject Clone()
        {
            var clone = new GameObject(name) { activeSelf = activeSelf };
            foreach (var component in _components)
            {
                var copy = (Component)Activator.CreateInstance(component.GetType());
                copy.gameObject = clone;
                copy.enabled = component.enabled;
                foreach (var field in component.GetType().GetFields())
                    field.SetValue(copy, field.GetValue(component));
                clone._components.Add(copy);
            }
            foreach (var child in transform.children)
                child.gameObject.Clone().transform.SetParent(clone.transform);
            return clone;
        }
    }

    public sealed class Transform : Component
    {
        readonly List<Transform> _children = new List<Transform>();
        public IEnumerable<Transform> children => _children;

        public Transform(GameObject owner) => gameObject = owner;

        public void SetParent(Transform parent)
        {
            parent._children.Add(this);
        }

        public Transform Find(string childName) =>
            _children.FirstOrDefault(child => child.gameObject.name == childName);
    }
}
