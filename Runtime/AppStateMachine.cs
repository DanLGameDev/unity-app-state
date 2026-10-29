using System;
using System.Collections.Generic;

namespace DGP.AppState
{
    public class AppStateMachine
    {
        private readonly Dictionary<Type, AppState> _states = new Dictionary<Type, AppState>();
        private readonly Stack<AppState> _stack = new Stack<AppState>();
        private readonly Action<string> _log;

        private AppState _current;
        private AppState _focused;

        public AppStateMachine(Action<string> log = null)
        {
            _log = log;
        }

        public IReadOnlyCollection<AppState> RegisteredStates => _states.Values;
        public AppState CurrentState => _current;
        public AppState FocusedState => _focused;
        public IReadOnlyCollection<AppState> StackedStates => _stack;

        public event Action Changed;

        public void RegisterState(AppState state)
        {
            var type = state.GetType();
            _states[type] = state;

            var parentType = GetParentType(type);
            if (parentType != null && _states.TryGetValue(parentType, out var parent))
                state.Parent = parent;
        }

        public T GetState<T>() where T : AppState
        {
            if (_states.TryGetValue(typeof(T), out var state))
                return (T)state;

            throw new InvalidOperationException($"State {typeof(T).Name} is not registered");
        }

        public void TransitionTo<T>() where T : AppState
        {
            if (!_states.TryGetValue(typeof(T), out var next))
                throw new InvalidOperationException($"State {typeof(T).Name} is not registered");

            if (_current == next && _stack.Count == 0)
                return;

            _log?.Invoke($"Transitioning to {typeof(T).Name}");

            SetFocus(null);

            while (_stack.Count > 0) {
                _stack.Pop().Deactivate();
            }

            if (_current != null) {
                var ancestor = FindCommonAncestor(_current, next);
                DeactivateAndUnloadTo(_current, ancestor);
                LoadAndActivateTo(next, ancestor);
            } else {
                LoadAndActivateTo(next, null);
            }

            _current = next;
            SetFocus(next);

            Changed?.Invoke();
        }

        public void Push<T>() where T : AppState, new()
        {
            _log?.Invoke($"Pushing {typeof(T).Name}");

            var state = new T();

            SetFocus(null);
            _stack.Push(state);
            state.Activate();
            SetFocus(state);

            Changed?.Invoke();
        }

        public void Pop()
        {
            if (_stack.Count == 0) return;

            var state = _stack.Peek();
            _log?.Invoke($"Popping {state.GetType().Name}");

            SetFocus(null);
            _stack.Pop();
            state.Deactivate();

            var beneath = _stack.Count > 0 ? _stack.Peek() : _current;
            SetFocus(beneath);

            Changed?.Invoke();
        }

        private void SetFocus(AppState next)
        {
            if (ReferenceEquals(_focused, next)) return;

            _focused?.Blur();
            _focused = next;
            _focused?.Focus();
        }

        private static void DeactivateAndUnloadTo(AppState from, AppState ancestor)
        {
            var state = from;

            while (state != null && state != ancestor) {
                state.Deactivate();
                state.Unload();
                state = state.Parent;
            }
        }

        private static void LoadAndActivateTo(AppState to, AppState ancestor)
        {
            var chain = new List<AppState>();
            var state = to;

            while (state != null && state != ancestor) {
                chain.Add(state);
                state = state.Parent;
            }

            chain.Reverse();

            foreach (var entry in chain) {
                entry.Load();
                entry.Activate();
            }
        }

        private static AppState FindCommonAncestor(AppState a, AppState b)
        {
            var ancestors = new HashSet<AppState>();
            var state = a;

            while (state != null) {
                ancestors.Add(state);
                state = state.Parent;
            }

            state = b;

            while (state != null) {
                if (ancestors.Contains(state))
                    return state;

                state = state.Parent;
            }

            return null;
        }

        private static Type GetParentType(Type stateType)
        {
            var type = stateType.BaseType;

            while (type != null) {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(AppState<>))
                    return type.GetGenericArguments()[0];

                type = type.BaseType;
            }

            return null;
        }
    }
}
