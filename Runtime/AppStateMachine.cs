using System;
using System.Collections.Generic;
using System.Linq;

namespace DGP.AppState
{
    public class AppStateMachine
    {
        private readonly Dictionary<Type, AppState> _states = new Dictionary<Type, AppState>();
        private readonly Stack<AppState> _stack = new Stack<AppState>();
        private readonly Queue<Action> _pending = new Queue<Action>();
        private readonly Action<string> _log;

        private AppState _current;
        private AppState _focused;
        private bool _running;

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

            if (_states.TryGetValue(type, out var existing) && IsActive(existing))
                throw new InvalidOperationException($"State {type.Name} cannot be replaced while it is active");

            _states[type] = state;
            state.Parent = FindRegistered(GetParentType(type));

            foreach (var child in _states.Values.Where(s => GetParentType(s.GetType()) == type)) {
                child.Parent = state;
            }
        }

        public T GetState<T>() where T : AppState
        {
            if (_states.TryGetValue(typeof(T), out var state))
                return (T)state;

            throw new InvalidOperationException($"State {typeof(T).Name} is not registered");
        }

        public void TransitionTo<T>() where T : AppState => Run(() => EnterState(GetState<T>()));

        public void Push<T>() where T : AppState => Run(() => PushOverlay(GetState<T>()));

        public void Pop() => Run(PopOverlay);

        // Lifecycle hooks may request further transitions; queueing them lets the current one finish first.
        private void Run(Action operation)
        {
            _pending.Enqueue(operation);

            if (_running)
                return;

            _running = true;

            try {
                while (_pending.Count > 0) {
                    _pending.Dequeue()();
                }
            } catch {
                _pending.Clear();
                throw;
            } finally {
                _running = false;
            }
        }

        private void EnterState(AppState next)
        {
            if (_current == next && _stack.Count == 0)
                return;

            EnsureParentsRegistered(next);

            _log?.Invoke($"Transitioning to {next.GetType().Name}");

            SetFocus(null);

            while (_stack.Count > 0) {
                ExitOverlay(_stack.Pop());
            }

            var ancestor = FindCommonAncestor(_current, next);
            DeactivateAndUnloadTo(_current, ancestor);
            LoadAndActivateTo(next, ancestor);

            _current = next;
            SetFocus(next);

            Changed?.Invoke();
        }

        private void PushOverlay(AppState state)
        {
            if (IsActive(state))
                throw new InvalidOperationException($"State {state.GetType().Name} is already active");

            _log?.Invoke($"Pushing {state.GetType().Name}");

            SetFocus(null);
            _stack.Push(state);
            state.Load();
            state.Activate();
            SetFocus(state);

            Changed?.Invoke();
        }

        private void PopOverlay()
        {
            if (_stack.Count == 0)
                return;

            var state = _stack.Peek();
            _log?.Invoke($"Popping {state.GetType().Name}");

            SetFocus(null);
            _stack.Pop();
            ExitOverlay(state);

            SetFocus(_stack.Count > 0 ? _stack.Peek() : _current);

            Changed?.Invoke();
        }

        private static void ExitOverlay(AppState state)
        {
            state.Deactivate();
            state.Unload();
        }

        private void SetFocus(AppState next)
        {
            if (ReferenceEquals(_focused, next)) return;

            _focused?.Blur();
            _focused = next;
            _focused?.Focus();
        }

        private bool IsActive(AppState state)
        {
            if (_stack.Contains(state))
                return true;

            for (var chain = _current; chain != null; chain = chain.Parent) {
                if (chain == state)
                    return true;
            }

            return false;
        }

        private AppState FindRegistered(Type type) =>
            type != null && _states.TryGetValue(type, out var state) ? state : null;

        private static void EnsureParentsRegistered(AppState state)
        {
            for (var chain = state; chain != null; chain = chain.Parent) {
                var parentType = GetParentType(chain.GetType());

                if (parentType != null && chain.Parent == null)
                    throw new InvalidOperationException($"State {chain.GetType().Name} requires its parent {parentType.Name} to be registered");
            }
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
