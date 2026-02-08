using Dk_Utils.Editor;
using Dk_Utils.EditorTools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;
using Toggle = UnityEngine.UIElements.Toggle;

namespace Dk_Utils.StateMachine.Editor {
    public class StateMachineEditorWindow : EditorWindow {
        [SerializeField]
        internal VisualTreeAsset visualTreeAsset;
        internal VisualTreeAsset itemTemplate;


        public static void Open(StateMachine target) {
            StateMachineEditorWindow[] windows = Resources.FindObjectsOfTypeAll<StateMachineEditorWindow>();
            foreach (StateMachineEditorWindow window in windows) {
                if (window.stateMachine == target) {
                    window.Focus();
                    return;
                }
            }

            StateMachineEditorWindow editorWindow = CreateWindow<StateMachineEditorWindow>(typeof(StateMachineEditorWindow), typeof(SceneView));
            editorWindow.Load(target);

            editorWindow.titleContent = new GUIContent($"{target.name}", EditorGUIUtility.ObjectContent(null, typeof(StateMachine)).image);
            editorWindow.Show();
        }


        [SerializeField]
        private StateMachine stateMachine;
        [SerializeField] private bool debuggingEnabled = false;

        private SerializedObject serializedObject;
        private SerializedObject runtimeSerializedObject;

        [SerializeField] private StateView stateView;
        [SerializeField] private ServiceView serviceView;
        [SerializeField] private BlackBoardView blackBoardView;
        [SerializeField] private StateMachineInspector inspector;


        #region debug
        [SerializeField]
        private GameObject target;

        private bool isDebugging = false;

        private RuntimeStateMachine runtimeStateMachine {
            get {
                if (target != null && target.TryGetComponent(out StateMachineRunner runner)) {
                    return runner.RuntimeStateMachine;
                }
                return null;
            }
        }

        #endregion

        public void Load(StateMachine target) {
            stateMachine = target;
            Initialize();
        }

        private void CreateGUI() {
            visualTreeAsset.CloneTree(rootVisualElement);
            SetUpPlanes();

            if (stateMachine != null) {
                Initialize();
            }
        }

        #region editor

        private void Initialize() {
            serializedObject = new SerializedObject(stateMachine);

            InitializeStateView();
            InitializeServiceView();
            InitializeBlackBoard();
            InitializeInspector();

            InitializeDebugger();
            if (!isDebugging) {
                UpdateViews();
                UpdateBlackboard();
            }
        }

        private void SetUpPlanes() {
            var twoPlaneSplitView = rootVisualElement.Q<TwoPlaneSplitView>("PlaneContainer");

            var mainPanel = rootVisualElement.Q<VisualElement>("MainPanel");
            mainPanel.RemoveFromHierarchy();
            twoPlaneSplitView.primary.Add(mainPanel);

            var sidePanel = rootVisualElement.Q<TwoPlaneSplitView>("SidePanel");
            sidePanel.RemoveFromHierarchy();
            twoPlaneSplitView.secondary.Add(sidePanel);

            var blackboard = rootVisualElement.Q<VisualElement>("Blackboard");
            blackboard.RemoveFromHierarchy();
            sidePanel.primary.Add(blackboard);

            var inspector = rootVisualElement.Q<VisualElement>("Inspector");
            inspector.RemoveFromHierarchy();
            sidePanel.secondary.Add(inspector);
        }


        private void InitializeStateView() {
            var listView = rootVisualElement.Q<ListView>("StateContainer");
            stateView = stateView ?? new StateView();
            stateView.Initialize(listView);
        }

        private void InitializeServiceView() {
            var listView = rootVisualElement.Q<ListView>("ServiceContainer");
            serviceView = serviceView ?? new ServiceView();
            serviceView.Initialize(listView);
        }

        private void InitializeBlackBoard() {
            var blackboardField = rootVisualElement.Q<VisualElement>("Blackboard");
            blackBoardView = blackBoardView ?? new BlackBoardView();
            blackBoardView.Initialize(blackboardField);
        }

        private void InitializeInspector() {
            var inspectorField = rootVisualElement.Q<VisualElement>("Inspector");
            inspector = inspector ?? new StateMachineInspector();
            inspector.Initialize(inspectorField);

            stateView.OnRequestEdit -= inspector.DrawInspector;
            serviceView.OnRequestEdit -= inspector.DrawInspector;

            stateView.OnRequestEdit += inspector.DrawInspector;
            serviceView.OnRequestEdit += inspector.DrawInspector;

            inspector.OnCheckAvailable += blackBoardView.CheckBlackboardVariable;
            inspector.OnAddRequest += blackBoardView.AddBlackboardVariable;

            blackBoardView.OnVariablesChange += inspector.OnVariablesChange;
        }

        private void ResetWindow() {
            stateView.Reset();
            serviceView?.Reset();
        }

        #endregion

        #region runtime debugging

        private void InitializeDebugger() {
            var debugToggle = rootVisualElement.Q<Toggle>("EnableDebugging");
            debugToggle.RegisterValueChangedCallback((e) => TryEnableDebugger(e.newValue));
            debugToggle.value = debuggingEnabled;

            var targetField = rootVisualElement.Q<ObjectField>("Target");
            targetField.allowSceneObjects = true;
            targetField.objectType = typeof(GameObject);
            targetField.value = target;

            var selectTargetButton = rootVisualElement.Q<Button>("SelectTarget");
            selectTargetButton.RegisterCallback<ClickEvent>(e => GetRuntimeTargets(selectTargetButton, targetField));
            selectTargetButton.SetEnabled(true);

            TryEnableDebugger(debuggingEnabled);
            UpdateDebugHeader();
        }

        private void OnHierarchyChange() {
            if (TrackTarget()) {
                if (debuggingEnabled && isDebugging) {
                    StopDebugging();
                }
            }
        }

        private bool TrackTarget() {
            if (target == null || !target.activeInHierarchy) {
                return false;
            }

            return false;
        }



        private void TryEnableDebugger(bool enable) {
            if(isDebugging == enable) {
                return;
            }

            inspector.ClearInspector();
            if (enable) {
                EnableDebugger();
            }
            else {
                DisableDebugger();
            }
        }

        private void EnableDebugger() {
            debuggingEnabled = true;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            if (Application.isPlaying) {
                StartDebugging();
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange obj) {
            if (debuggingEnabled) {
                if (obj == PlayModeStateChange.EnteredPlayMode) {
                    StartDebugging();
                }
                else {
                    StopDebugging();
                }
            }
        }

        private void DisableDebugger() {
            debuggingEnabled = false;
            if (isDebugging) {
                StopDebugging();
            }
        }

        private void StartDebugging() {
            if (!Application.isPlaying || target == null || !target.activeInHierarchy) {
                return;
            }

            isDebugging = true;

            runtimeSerializedObject = new SerializedObject(target.GetComponent<StateMachineRunner>());

            UpdateDebugHeader();
            UpdateViews();
            UpdateBlackboard();

        }

        private void StopDebugging() {
            if (!isDebugging) {
                return;
            }

            isDebugging = false;
            runtimeSerializedObject = null;
            UpdateDebugHeader();
            UpdateViews();
            UpdateBlackboard();
        }

        private void UpdateBlackboard() {
            blackBoardView.UnbindBlackBoard();
            SerializedProperty blackboardProp = null;
            if (isDebugging) {
                var runtimeSMProp = runtimeSerializedObject.FindProperty("RuntimeStateMachine");
                blackboardProp = runtimeSMProp.FindPropertyRelative("<BlackBoard>k__BackingField");
            }
            else {
                blackboardProp = serializedObject.FindProperty("BlackBoard");
            }
            blackBoardView.BindBlackBoard(blackboardProp);
        }

        private void UpdateViews() {
            stateView.Reset();
            serviceView.Reset();

            if (isDebugging) {
                var runtimeSMProp = runtimeSerializedObject.FindProperty("RuntimeStateMachine");

                var runtimeStatesProp = runtimeSMProp.FindPropertyRelative("runtimeStates");
                stateView.DrawRuntimeDebuggingView(runtimeStatesProp, runtimeStateMachine);
                
                var runtimeServicesProp = runtimeSMProp.FindPropertyRelative("runtimeServices");
                serviceView.DrawRuntimeDebuggingView(runtimeServicesProp, runtimeStateMachine);
            }
            else {
                var statesProp = serializedObject.FindProperty("states");
                stateView.DrawDefault(statesProp, stateMachine);

                var servicesProp = serializedObject.FindProperty("services");
                serviceView.DrawDefault(servicesProp, stateMachine);
            }
        }

        private void UpdateDebugHeader() {
            var debugHeader = rootVisualElement.Q<VisualElement>("DebugHeader");
            debugHeader.EnableInClassList("debug-header", isDebugging);
        }

        private List<GameObject> FindTargets() {
            return GameObject.FindObjectsByType<StateMachineRunner>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Where(r => r.StateMachine == stateMachine)
                    .Select(r => r.gameObject).ToList();
        }

        private void GetRuntimeTargets(VisualElement element, ObjectField targetField) {
            if (EditorSceneManager.GetActiveScene().IsValid()) {
                var targets = FindTargets();
                targets.Insert(0, null);

                var pickerWindow = CustomPickerWindow.GetInstance();
                foreach (var target in targets) {
                    pickerWindow.AddItem(
                        target?.name ?? "None",
                        () => {
                            this.target = target;
                            targetField.value = target;

                            TryEnableDebugger(target != null && debuggingEnabled);
                        }
                    );
                }

                pickerWindow.Show(element.worldBound, "Select Target");
            }
        }

        public void CheckForVariables(object obj) {
            var refs = GetBlackboardVariables(obj);

            var bb = isDebugging ? runtimeStateMachine.BlackBoard : stateMachine.BlackBoard;

            foreach(var variable in refs) {
                variable.ResolveVariable(bb);
            }

            if (isDebugging) {
                runtimeSerializedObject?.Update();
            }
            else {
                serializedObject.Update();
            }
        }

        public List<IBlackBoardVariableReference> GetBlackboardVariables(object obj) {
            if (obj == null)
                return new();

            var list = obj.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(field => typeof(IBlackBoardVariableReference)
                    .IsAssignableFrom(field.FieldType)).Select(field => field.GetValue(obj) as IBlackBoardVariableReference);

            foreach(var l in list) {
                Debug.Log(l == null);
            }

            return list.Where(v => v != null)
                .ToList();

        }

        #endregion
    }
}
