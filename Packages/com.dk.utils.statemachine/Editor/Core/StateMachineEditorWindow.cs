using Dk_Utils.Editor;
using Dk_Utils.StateMachine;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;
using Toggle = UnityEngine.UIElements.Toggle;

namespace Dk_Utils.StateMachine.Editor {
    public class StateMachineEditorWindow : EditorWindow {

        private const string uxmlPath = "Packages/com.dk.utils.statemachine/Editor/Core/UI/StateMachineEditorWindow.uxml";

        [SerializeField]
        internal VisualTreeAsset visualTreeAsset;

        [System.Serializable]
        public class DebugObject : ScriptableObject {
            public Dk_Utils.StateMachine.StateMachine StateMachine;
        }


        public static void Open(StateMachineDefinition target) {
            StateMachineEditorWindow[] windows = Resources.FindObjectsOfTypeAll<StateMachineEditorWindow>();
            foreach (StateMachineEditorWindow window in windows) {
                if (window.stateDefinition == target) {
                    window.Focus();
                    return;
                }
            }

            StateMachineEditorWindow editorWindow = CreateWindow<StateMachineEditorWindow>(typeof(StateMachineEditorWindow), typeof(SceneView));
            editorWindow.Load(target);

            editorWindow.titleContent = new GUIContent($"{target.name}", EditorGUIUtility.ObjectContent(null, typeof(StateMachineDefinition)).image);
            editorWindow.Show();
        }

        public static void Open(Dk_Utils.StateMachine.StateMachine stateMachine) {
            StateMachineEditorWindow[] windows = Resources.FindObjectsOfTypeAll<StateMachineEditorWindow>();
            foreach (StateMachineEditorWindow window in windows) {
                if (!window.subSMDebugMode) {
                    continue;
                }

                if (window.stateMachine == stateMachine) {
                    window.Focus();
                    return;
                }
            }

            StateMachineEditorWindow editorWindow = CreateWindow<StateMachineEditorWindow>(typeof(StateMachineEditorWindow), typeof(SceneView));
            editorWindow.LoadSubSM(stateMachine);

            editorWindow.titleContent = new GUIContent($"{stateMachine.definition.name}", EditorGUIUtility.ObjectContent(null, typeof(StateMachineDefinition)).image);
            editorWindow.Show();
        }


        [SerializeField]
        private StateMachineDefinition stateDefinition;
        [SerializeField] private bool debuggingEnabled = false;

        private SerializedObject stateDefinitionSerializedObject;
        private SerializedObject stateMachineSerializedObject;

        [SerializeField] protected ContextProviderView contextProviderView;
        [SerializeField] private StateView stateView;
        [SerializeField] private ServiceView serviceView;
        [SerializeField] private BlackBoardView blackBoardView;
        [SerializeField] private StateMachineInspector inspector;


        #region sub-sm debug
        private Dk_Utils.StateMachine.StateMachine subStateMachine;
        private bool subSMDebugMode = false;
        #endregion

        #region debug
        [SerializeField]
        private GameObject target;

        private bool isDebugging = false;

        private Dk_Utils.StateMachine.StateMachine stateMachine {
            get {
                if (subSMDebugMode) {
                    return subStateMachine;
                }

                if (target != null && target.TryGetComponent(out StateMachineRunner runner)) {
                    return runner.StateMachine;
                }
                return null;
            }
        }

        #endregion

        public void Load(StateMachineDefinition target) {
            stateDefinition = target;
            Initialize();
        }


        public void LoadSubSM(Dk_Utils.StateMachine.StateMachine target) {
            subStateMachine = target;
            isDebugging = false;
            subSMDebugMode = true;

            Initialize();
        }

        private void CreateGUI() {
            visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            visualTreeAsset.CloneTree(rootVisualElement);
            SetUpPlanes();

            if (stateDefinition != null || subSMDebugMode && subStateMachine != null) {
                Initialize();
            }
        }

        #region state definition editor

        private void Initialize() {

            if (!subSMDebugMode) {
                stateDefinitionSerializedObject = new SerializedObject(stateDefinition);
            }

            InitializeContextProviderView();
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

        private void InitializeContextProviderView() {
            var listView = rootVisualElement.Q<ListView>("ContextProviderContainer");
            contextProviderView = contextProviderView ?? new ContextProviderView();
            contextProviderView.Initialize(listView);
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

            contextProviderView.OnRequestEdit -= inspector.DrawInspector;
            stateView.OnRequestEdit -= inspector.DrawInspector;
            serviceView.OnRequestEdit -= inspector.DrawInspector;

            contextProviderView.OnRequestEdit += inspector.DrawInspector;
            stateView.OnRequestEdit += inspector.DrawInspector;
            serviceView.OnRequestEdit += inspector.DrawInspector;

            inspector.OnCheckAvailable += blackBoardView.CheckBlackboardVariable;
            inspector.OnAddRequest += blackBoardView.AddBlackboardVariable;

            blackBoardView.OnVariablesChange += inspector.OnVariablesChange;
        }

        private void ResetWindow() {
            contextProviderView?.Reset();
            stateView?.Reset();
            serviceView?.Reset();
        }

        #endregion

        #region state machine debugging

        private void InitializeDebugger() {
            var debugToggle = rootVisualElement.Q<Toggle>("EnableDebugging");
            var targetField = rootVisualElement.Q<ObjectField>("Target");
            var selectTargetButton = rootVisualElement.Q<Button>("SelectTarget");

            targetField.allowSceneObjects = true;
            targetField.objectType = typeof(GameObject);

            if (subSMDebugMode) {
                debugToggle.SetEnabled(false);
                targetField.SetEnabled(false);
                selectTargetButton.SetEnabled(false);
                targetField.value = stateMachine.BlackBoard.GameObject;
            }
            else {
                debugToggle.RegisterValueChangedCallback((e) => TryEnableDebugger(e.newValue));
                debugToggle.value = debuggingEnabled;

                targetField.value = target;
                selectTargetButton.RegisterCallback<ClickEvent>(e => GetSceneObjectsWithStateDefinition(selectTargetButton, targetField));
                selectTargetButton.SetEnabled(true);
            }



            TryEnableDebugger(subSMDebugMode || debuggingEnabled);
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
            if (isDebugging == enable) {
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
            if (subSMDebugMode) {
                if (obj == PlayModeStateChange.ExitingPlayMode) {
                    Close();
                }

                return;
            }


            if (isDebugging) {
                inspector.ClearInspector();
            }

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
            if (!Application.isPlaying) {
                return;
            }

            if ((!subSMDebugMode || subStateMachine == null) && (target == null || !target.activeInHierarchy)) {
                return;
            }

            isDebugging = true;

            if (subSMDebugMode) {
                var so = ScriptableObject.CreateInstance<DebugObject>();
                so.StateMachine = stateMachine;
                stateMachineSerializedObject = new SerializedObject(so);
            }
            else {
                stateMachineSerializedObject = new SerializedObject(target.GetComponent<StateMachineRunner>());
            }


            UpdateDebugHeader();
            UpdateViews();
            UpdateBlackboard();

        }

        private void StopDebugging() {
            if (!isDebugging) {
                return;
            }

            isDebugging = false;
            stateMachineSerializedObject = null;
            UpdateDebugHeader();
            UpdateViews();
            UpdateBlackboard();
        }

        private void UpdateBlackboard() {
            blackBoardView.UnbindBlackBoard();
            SerializedProperty blackboardProp = null;
            if (isDebugging) {
                var stateMachineProp = stateMachineSerializedObject.FindProperty("StateMachine");
                blackboardProp = stateMachineProp.FindPropertyRelative("<BlackBoard>k__BackingField");
            }
            else {
                blackboardProp = stateDefinitionSerializedObject.FindProperty("BlackBoard");
            }
            blackBoardView.BindBlackBoard(blackboardProp);
        }

        private void UpdateViews() {
            contextProviderView.Reset();
            stateView.Reset();
            serviceView.Reset();

            if (isDebugging) {
                var runtimeSMProp = stateMachineSerializedObject.FindProperty("StateMachine");

                var runtimeStatesProp = runtimeSMProp.FindPropertyRelative("states");
                stateView.DrawDebuggingView(runtimeStatesProp);

                var runtimeServicesProp = runtimeSMProp.FindPropertyRelative("services");
                serviceView.DrawDebuggingView(runtimeServicesProp);

                var contextProvidersProp = runtimeSMProp.FindPropertyRelative("contextProviders");
                contextProviderView.DrawDebuggingView(contextProvidersProp);
            }
            else {
                var statesProp = stateDefinitionSerializedObject.FindProperty("states");
                stateView.DrawDefaultView(statesProp);

                var servicesProp = stateDefinitionSerializedObject.FindProperty("services");
                serviceView.DrawDefaultView(servicesProp);

                var contextProvidersProp = stateDefinitionSerializedObject.FindProperty("contextProviders");
                contextProviderView.DrawDefaultView(contextProvidersProp);
            }
        }

        private void UpdateDebugHeader() {
            var debugHeader = rootVisualElement.Q<VisualElement>("DebugHeader");
            debugHeader.EnableInClassList("debug-header", isDebugging);
        }

        private List<GameObject> FindTargets() {
            return GameObject.FindObjectsByType<StateMachineRunner>(FindObjectsInactive.Exclude)
                    .Where(r => r.StateDefinition == stateDefinition)
                    .Select(r => r.gameObject).ToList();
        }

        private void GetSceneObjectsWithStateDefinition(VisualElement element, ObjectField targetField) {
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

            var bb = isDebugging ? stateMachine.BlackBoard : stateDefinition.BlackBoard;

            foreach (var variable in refs) {
                variable.ResolveVariable(bb);
            }

            if (isDebugging) {
                stateMachineSerializedObject?.Update();
            }
            else {
                stateDefinitionSerializedObject.Update();
            }
        }

        public List<IBlackBoardVariableRef> GetBlackboardVariables(object obj) {
            if (obj == null)
                return new();

            var list = obj.GetType()
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(field => typeof(IBlackBoardVariableRef)
                    .IsAssignableFrom(field.FieldType)).Select(field => field.GetValue(obj) as IBlackBoardVariableRef);

            foreach (var l in list) {
                Debug.Log(l == null);
            }

            return list.Where(v => v != null)
                .ToList();

        }

        #endregion
    }
}
