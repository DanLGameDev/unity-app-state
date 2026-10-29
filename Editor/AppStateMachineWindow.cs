using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DGP.AppState.Editor
{
    public class AppStateMachineWindow : EditorWindow
    {
        private static readonly Color ActiveColor = new Color(0.25f, 0.55f, 0.3f, 0.35f);
        private static readonly Color FocusedColor = new Color(0.9f, 0.65f, 0.1f, 0.55f);
        private static readonly Color InactiveColor = new Color(0.5f, 0.5f, 0.5f, 0.12f);

        private AppStateMachine _subscribed;

        [MenuItem("Tools/App State Machine")]
        private static void Open() => GetWindow<AppStateMachineWindow>("App State Machine");

        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            Unsubscribe();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change) => Repaint();

        private void Update()
        {
            // The machine is registered at runtime, usually after this window is already open.
            var machine = FindMachine();
            if (machine == _subscribed) return;

            Unsubscribe();
            _subscribed = machine;

            if (_subscribed != null)
                _subscribed.Changed += Repaint;
        }

        // The DGP namespace has a ServiceLocator namespace that shadows the class by its simple name.
        private static AppStateMachine FindMachine() =>
            DGP.ServiceLocator.ServiceLocator.GetServiceOrDefault<AppStateMachine>();

        private void Unsubscribe()
        {
            if (_subscribed != null)
                _subscribed.Changed -= Repaint;

            _subscribed = null;
        }

        private void OnGUI()
        {
            var machine = FindMachine();

            if (!Application.isPlaying || machine == null) {
                EditorGUILayout.HelpBox("Enter play mode to inspect the running state machine.", MessageType.Info);
                return;
            }

            DrawLegend();
            EditorGUILayout.Space(6);

            var roots = machine.RegisteredStates.Where(s => s.Parent == null);
            var childrenByParent = machine.RegisteredStates
                .Where(s => s.Parent != null)
                .ToLookup(s => s.Parent);

            var activeChain = new HashSet<AppState>();

            for (var state = machine.CurrentState; state != null; state = state.Parent) {
                activeChain.Add(state);
            }

            EditorGUILayout.LabelField("Registered states", EditorStyles.boldLabel);

            foreach (var root in roots.OrderBy(s => s.GetType().Name)) {
                DrawState(root, machine, childrenByParent, activeChain, 0);
            }

            EditorGUILayout.Space(10);
            DrawStack(machine);
        }

        private static void DrawLegend()
        {
            using (new EditorGUILayout.HorizontalScope()) {
                DrawSwatch(ActiveColor, "In active chain");
                DrawSwatch(FocusedColor, "Focused");
                DrawSwatch(InactiveColor, "Registered, inactive");
            }
        }

        private static void DrawSwatch(Color color, string label)
        {
            var rect = GUILayoutUtility.GetRect(14, 14, GUILayout.Width(14));
            EditorGUI.DrawRect(rect, color);
            GUILayout.Label(label, GUILayout.ExpandWidth(false));
            GUILayout.Space(12);
        }

        private static void DrawState(AppState state, AppStateMachine machine, ILookup<AppState, AppState> childrenByParent,
            HashSet<AppState> activeChain, int depth)
        {
            var isActive = activeChain.Contains(state);
            var isFocused = machine.FocusedState == state;
            var color = isFocused ? FocusedColor : isActive ? ActiveColor : InactiveColor;
            var suffix = isFocused ? "  [focused]" : isActive ? "  [active]" : string.Empty;

            DrawRow(state.GetType().Name + suffix, color, depth);

            foreach (var child in childrenByParent[state].OrderBy(s => s.GetType().Name)) {
                DrawState(child, machine, childrenByParent, activeChain, depth + 1);
            }
        }

        private static void DrawStack(AppStateMachine machine)
        {
            EditorGUILayout.LabelField("Pushed overlays (top-most first)", EditorStyles.boldLabel);

            if (machine.StackedStates.Count == 0) {
                EditorGUILayout.LabelField("(none)", EditorStyles.miniLabel);
                return;
            }

            foreach (var overlay in machine.StackedStates) {
                var isFocused = machine.FocusedState == overlay;
                var suffix = isFocused ? "  [focused]" : string.Empty;

                DrawRow(overlay.GetType().Name + suffix, isFocused ? FocusedColor : ActiveColor, 0);
            }
        }

        private static void DrawRow(string label, Color color, int depth)
        {
            using (var row = new EditorGUILayout.HorizontalScope(GUILayout.Height(20))) {
                EditorGUI.DrawRect(row.rect, color);
                GUILayout.Space(depth * 18 + 4);
                GUILayout.Label(label, EditorStyles.label);
            }
        }
    }
}
