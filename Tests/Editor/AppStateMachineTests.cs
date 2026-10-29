using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace DGP.AppState.Editor.Tests
{
    public class AppStateMachineTests
    {
        private static readonly List<string> Events = new List<string>();

        private AppStateMachine _machine;

        [SetUp]
        public void SetUp()
        {
            Events.Clear();
            _machine = new AppStateMachine();
            _machine.RegisterState(new RootState());
            _machine.RegisterState(new ChildAState());
            _machine.RegisterState(new ChildBState());
            _machine.RegisterState(new OtherState());
            _machine.RegisterState(new OverlayState());
        }

        [Test]
        public void TransitionTo_UnregisteredState_Throws()
        {
            var empty = new AppStateMachine();

            Assert.Throws<InvalidOperationException>(() => empty.TransitionTo<RootState>());
        }

        [Test]
        public void TransitionTo_FirstState_LoadsActivatesAndFocuses()
        {
            _machine.TransitionTo<OtherState>();

            Assert.AreEqual(new[] { "Other.Load", "Other.Activate", "Other.Focus" }, Events);
            Assert.AreSame(_machine.GetState<OtherState>(), _machine.CurrentState);
            Assert.AreSame(_machine.GetState<OtherState>(), _machine.FocusedState);
        }

        [Test]
        public void TransitionTo_Child_EntersParentFirst()
        {
            _machine.TransitionTo<ChildAState>();

            Assert.AreEqual(new[] { "Root.Load", "Root.Activate", "ChildA.Load", "ChildA.Activate", "ChildA.Focus" }, Events);
        }

        [Test]
        public void RegisterState_LinksParentWhenParentRegisteredFirst()
        {
            Assert.AreSame(_machine.GetState<RootState>(), _machine.GetState<ChildAState>().Parent);
            Assert.IsNull(_machine.GetState<RootState>().Parent);
        }

        [Test]
        public void TransitionTo_Sibling_KeepsParentActive()
        {
            _machine.TransitionTo<ChildAState>();
            Events.Clear();

            _machine.TransitionTo<ChildBState>();

            Assert.AreEqual(new[] { "ChildA.Blur", "ChildA.Deactivate", "ChildA.Unload", "ChildB.Load", "ChildB.Activate", "ChildB.Focus" }, Events);
        }

        [Test]
        public void TransitionTo_UnrelatedState_UnloadsWholeChainChildFirst()
        {
            _machine.TransitionTo<ChildAState>();
            Events.Clear();

            _machine.TransitionTo<OtherState>();

            Assert.AreEqual(new[]
            {
                "ChildA.Blur", "ChildA.Deactivate", "ChildA.Unload", "Root.Deactivate", "Root.Unload",
                "Other.Load", "Other.Activate", "Other.Focus"
            }, Events);
        }

        [Test]
        public void TransitionTo_CurrentStateWithEmptyStack_DoesNothing()
        {
            _machine.TransitionTo<OtherState>();
            Events.Clear();

            _machine.TransitionTo<OtherState>();

            Assert.IsEmpty(Events);
        }

        [Test]
        public void TransitionTo_RaisesChanged()
        {
            var count = 0;
            _machine.Changed += () => count++;

            _machine.TransitionTo<OtherState>();

            Assert.AreEqual(1, count);
        }

        [Test]
        public void Push_ActivatesOverlayAndMovesFocus()
        {
            _machine.TransitionTo<OtherState>();
            Events.Clear();

            _machine.Push<OverlayState>();

            Assert.AreEqual(new[] { "Other.Blur", "Overlay.Activate", "Overlay.Focus" }, Events);
            Assert.AreEqual(1, _machine.StackedStates.Count);
            Assert.IsInstanceOf<OverlayState>(_machine.FocusedState);
            Assert.IsInstanceOf<OtherState>(_machine.CurrentState);
        }

        [Test]
        public void Pop_DeactivatesOverlayAndRestoresFocus()
        {
            _machine.TransitionTo<OtherState>();
            _machine.Push<OverlayState>();
            Events.Clear();

            _machine.Pop();

            Assert.AreEqual(new[] { "Overlay.Blur", "Overlay.Deactivate", "Other.Focus" }, Events);
            Assert.IsEmpty(_machine.StackedStates);
            Assert.IsInstanceOf<OtherState>(_machine.FocusedState);
        }

        [Test]
        public void Pop_WithEmptyStack_DoesNothing()
        {
            _machine.TransitionTo<OtherState>();
            Events.Clear();

            _machine.Pop();

            Assert.IsEmpty(Events);
        }

        [Test]
        public void TransitionTo_ClearsPushedOverlays()
        {
            _machine.TransitionTo<OtherState>();
            _machine.Push<OverlayState>();

            _machine.TransitionTo<RootState>();

            Assert.IsEmpty(_machine.StackedStates);
            Assert.IsInstanceOf<RootState>(_machine.FocusedState);
        }

        [Test]
        public void Log_ReceivesTransitionMessages()
        {
            var messages = new List<string>();
            var logged = new AppStateMachine(messages.Add);
            logged.RegisterState(new OtherState());

            logged.TransitionTo<OtherState>();

            CollectionAssert.AreEqual(new[] { "Transitioning to OtherState" }, messages);
        }

        private abstract class RecordingState : AppState
        {
            private readonly string _name;

            protected RecordingState(string name)
            {
                _name = name;
            }

            public override void Load() => Events.Add(_name + ".Load");
            public override void Unload() => Events.Add(_name + ".Unload");
            public override void Activate() => Events.Add(_name + ".Activate");
            public override void Deactivate() => Events.Add(_name + ".Deactivate");
            public override void Focus() => Events.Add(_name + ".Focus");
            public override void Blur() => Events.Add(_name + ".Blur");
        }

        private abstract class RecordingChildState : AppState<RootState>
        {
            private readonly string _name;

            protected RecordingChildState(string name)
            {
                _name = name;
            }

            public override void Load() => Events.Add(_name + ".Load");
            public override void Unload() => Events.Add(_name + ".Unload");
            public override void Activate() => Events.Add(_name + ".Activate");
            public override void Deactivate() => Events.Add(_name + ".Deactivate");
            public override void Focus() => Events.Add(_name + ".Focus");
            public override void Blur() => Events.Add(_name + ".Blur");
        }

        private class RootState : RecordingState
        {
            public RootState() : base("Root") { }
        }

        private class ChildAState : RecordingChildState
        {
            public ChildAState() : base("ChildA") { }
        }

        private class ChildBState : RecordingChildState
        {
            public ChildBState() : base("ChildB") { }
        }

        private class OtherState : RecordingState
        {
            public OtherState() : base("Other") { }
        }

        private class OverlayState : RecordingState
        {
            public OverlayState() : base("Overlay") { }
        }
    }
}
