using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Metroidbrainia.Hand3DExperiment.Editor
{
    // Stores calibration values only: never copy runtime state, camera references or action bindings.
    public static class Hand3DOKViewCalibration
    {
        private const string Key = "Metroidbrainia.OKView.Calibration.v1";
        private static readonly string[] Vectors = { "openingPosition", "openingOffsetInHand", "cameraEulerOffset", "forearmEulerOffset", "wristEulerOffset" };
        private static readonly string[] Scalars = { "presentationScale", "targetFieldOfView", "entryDuration", "exitDuration", "smoothing" };
        [Serializable] private sealed class Snapshot
        {
            public int version = 1;
            public string owner;
            public Vector3[] vectors;
            public float[] scalars;
            public bool hasAnchor;
            public Vector3 anchorPosition, anchorScale;
            public Quaternion anchorRotation;
        }

        private static void CheckOwner(Hand3DOKView view)
        {
            if (view == null || EditorUtility.IsPersistent(view)
                || (view.gameObject.scene.path != "Assets/Scenes/Prototype_3DIntegration.unity" && view.gameObject.scene.path != "Assets/Scenes/TestArmScene.unity"))
                throw new InvalidOperationException("Calibration is restricted to the two Hand3D scene instances.");
        }

        public static Transform CreateAnchor(Hand3DOKView view)
        {
            CheckOwner(view);
            if (view.OpeningAnchor != null) return view.OpeningAnchor;
            if (view.CalibrationHand == null) throw new InvalidOperationException("Initialize the rig before creating its opening anchor.");
            var data = new SerializedObject(view);
            var child = new GameObject("OKOpeningAnchor");
            Undo.RegisterCreatedObjectUndo(child, "Create OK opening anchor");
            child.transform.SetParent(view.CalibrationHand, false);
            child.transform.localPosition = data.FindProperty("openingOffsetInHand").vector3Value;
            data.FindProperty("okOpeningAnchor").objectReferenceValue = child.transform;
            data.ApplyModifiedProperties();
            return child.transform;
        }

        public static void Copy(Hand3DOKView view)
        {
            CheckOwner(view);
            var id = GlobalObjectId.GetGlobalObjectIdSlow(view);
            if (id.targetObjectId == 0) throw new InvalidOperationException("Create and save the OK View component outside Play before copying calibration.");
            var data = new SerializedObject(view);
            var snapshot = new Snapshot { owner = id.ToString(), vectors = new Vector3[Vectors.Length], scalars = new float[Scalars.Length] };
            for (int i = 0; i < Vectors.Length; i++) snapshot.vectors[i] = data.FindProperty(Vectors[i]).vector3Value;
            for (int i = 0; i < Scalars.Length; i++) snapshot.scalars[i] = data.FindProperty(Scalars[i]).floatValue;
            var anchor = view.OpeningAnchor;
            snapshot.hasAnchor = anchor != null;
            if (anchor != null)
            {
                if (anchor.parent != view.CalibrationHand)
                    throw new InvalidOperationException("For persistent calibration, parent OKOpeningAnchor directly to the wrist.");
                snapshot.anchorPosition = anchor.localPosition; snapshot.anchorRotation = anchor.localRotation; snapshot.anchorScale = anchor.localScale;
            }
            string json = JsonUtility.ToJson(snapshot);
            SessionState.SetString(Key, json); EditorGUIUtility.systemCopyBuffer = json;
        }

        public static void Apply(Hand3DOKView view)
        {
            CheckOwner(view);
            if (Application.isPlaying) throw new InvalidOperationException("Apply calibration after leaving Play.");
            string json = SessionState.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) throw new InvalidOperationException("Copy calibration before leaving Play first.");
            var snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (snapshot == null || snapshot.version != 1 || snapshot.owner != GlobalObjectId.GetGlobalObjectIdSlow(view).ToString()
                || snapshot.vectors == null || snapshot.vectors.Length != Vectors.Length || snapshot.scalars == null || snapshot.scalars.Length != Scalars.Length)
                throw new InvalidOperationException("The saved calibration belongs to a different component or has an incompatible format.");
            if (snapshot.hasAnchor && view.OpeningAnchor != null && view.OpeningAnchor.parent != view.CalibrationHand)
                throw new InvalidOperationException("Parent OKOpeningAnchor directly to the wrist before applying calibration.");
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Apply OK View calibration");
            var data = new SerializedObject(view);
            for (int i = 0; i < Vectors.Length; i++) data.FindProperty(Vectors[i]).vector3Value = snapshot.vectors[i];
            for (int i = 0; i < Scalars.Length; i++) data.FindProperty(Scalars[i]).floatValue = snapshot.scalars[i];
            data.ApplyModifiedProperties();
            if (snapshot.hasAnchor)
            {
                var anchor = CreateAnchor(view); Undo.RecordObject(anchor, "Apply opening anchor calibration");
                anchor.localPosition = snapshot.anchorPosition; anchor.localRotation = snapshot.anchorRotation; anchor.localScale = snapshot.anchorScale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(anchor);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(view);
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene); Undo.CollapseUndoOperations(group);
        }
    }

    [CustomEditor(typeof(Hand3DOKView))]
    public sealed class Hand3DOKViewInspector : UnityEditor.Editor
    {
        private string message;
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var view = (Hand3DOKView)target;
            EditorGUILayout.Space();
            if (GUILayout.Button("Create / Select OKOpeningAnchor")) Run(() =>
            {
                var anchor = Hand3DOKViewCalibration.CreateAnchor(view);
                EditorGUIUtility.PingObject(anchor); SceneView.RepaintAll();
                message = "Move the anchor with the Scene view position handle to the visible opening centre.";
            });
            using (new EditorGUI.DisabledScope(!Application.isPlaying || !view.IsPresenting || view.IsExiting || view.Weight < 1f))
                if (GUILayout.Button("Align Opening To Screen Center")) Run(() =>
                {
                    Undo.RecordObject(view, "Align OK opening");
                    message = view.TryAlignOpeningToScreenCenter(out string reason) ? "Opening aligned. Copy calibration before leaving Play." : reason;
                    SceneView.RepaintAll();
                });
            if (GUILayout.Button("Copy Calibration (before leaving Play)")) Run(() =>
            { Hand3DOKViewCalibration.Copy(view); message = "Calibration copied to this Editor session and clipboard. Stop Play, then apply to this component."; });
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("Apply Copied Calibration")) Run(() =>
                { Hand3DOKViewCalibration.Apply(view); message = "Calibration applied with Undo. Save the scene explicitly to keep it."; });
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
        }
        private void Run(Action action)
        { try { action(); } catch (Exception exception) { message = exception.Message; } }
        private void OnSceneGUI()
        {
            var anchor = ((Hand3DOKView)target).OpeningAnchor;
            if (anchor == null) return;
            Handles.color = Color.cyan; Handles.Label(anchor.position, "OKOpeningAnchor");
            EditorGUI.BeginChangeCheck(); Vector3 position = Handles.PositionHandle(anchor.position, anchor.rotation);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(anchor, "Move OK opening anchor"); anchor.position = position;
                PrefabUtility.RecordPrefabInstancePropertyModifications(anchor);
            }
        }
    }

    public static class Hand3DOKViewPreparation
    {
        public const string ActionPath = "Assets/Experiments/Hand3D/Actions/OKView.asset";

        [MenuItem("GameObject/Metroidbrainia/Hand 3D/Prepare OK View", false, 16)]
        private static void PrepareSelected()
        {
            var rig = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<Hand3DRig>() : null;
            if (Application.isPlaying || rig == null || EditorUtility.IsPersistent(rig)
                || (rig.gameObject.scene.path != "Assets/Scenes/Prototype_3DIntegration.unity" && rig.gameObject.scene.path != "Assets/Scenes/TestArmScene.unity"))
                throw new InvalidOperationException("Select the scene rig in Prototype_3DIntegration or TestArmScene outside Play.");
            Prepare(rig);
        }

        public static void Prepare(Hand3DRig rig)
        {
            if (Application.isPlaying || rig == null || EditorUtility.IsPersistent(rig)
                || (rig.gameObject.scene.path != "Assets/Scenes/Prototype_3DIntegration.unity" && rig.gameObject.scene.path != "Assets/Scenes/TestArmScene.unity"))
                throw new InvalidOperationException("OK View preparation is restricted to the two Hand3D scenes.");
            var actions = rig.GetComponent<Hand3DPoseActions>();
            if (actions == null) throw new InvalidOperationException("The rig needs Hand3DPoseActions.");
            var data = new SerializedObject(actions); var bindings = data.FindProperty("bindings");
            int index = -1;
            for (int i = 0; i < bindings.arraySize; i++)
                if (bindings.GetArrayElementAtIndex(i).FindPropertyRelative("gesture").intValue == 3)
                {
                    if (index >= 0) throw new InvalidOperationException("Duplicate OK bindings. Resolve them before preparation.");
                    index = i;
                }
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Prepare Hand3D OK View");
            var definition = AssetDatabase.LoadAssetAtPath<Hand3DOKViewAction>(ActionPath);
            if (definition == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(ActionPath) != null) throw new InvalidOperationException("OKView.asset exists with another type.");
                definition = ScriptableObject.CreateInstance<Hand3DOKViewAction>();
                var settings = new SerializedObject(definition);
                settings.FindProperty("allowedModes").intValue = (int)Hand3DActionModes.Exploration;
                settings.FindProperty("requiresArmControl").boolValue = true; settings.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(definition, ActionPath); Undo.RegisterCreatedObjectUndo(definition,"Create OK View action");
            }
            if (rig.GetComponent<Hand3DOKView>() == null) Undo.AddComponent<Hand3DOKView>(rig.gameObject);
            Undo.RecordObject(actions,"Bind OK View action");
            if (index < 0)
            {
                index = bindings.arraySize; bindings.arraySize++;
                var added = bindings.GetArrayElementAtIndex(index);
                added.FindPropertyRelative("gesture").intValue = 3; added.FindPropertyRelative("actions").arraySize = 0;
                added.FindPropertyRelative("onEvent").FindPropertyRelative("m_PersistentCalls.m_Calls").arraySize = 0;
                added.FindPropertyRelative("invokeOriginalGestureEvent").boolValue = true;
            }
            var list = bindings.GetArrayElementAtIndex(index).FindPropertyRelative("actions");
            bool found = false;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue is Hand3DOKViewAction) found = true;
            if (!found) { int i = list.arraySize; list.arraySize++; list.GetArrayElementAtIndex(i).objectReferenceValue = definition; }
            data.ApplyModifiedProperties(); PrefabUtility.RecordPrefabInstancePropertyModifications(actions);
            EditorSceneManager.MarkSceneDirty(rig.gameObject.scene); Undo.CollapseUndoOperations(group); AssetDatabase.SaveAssetIfDirty(definition);
            Debug.Log("OK View prepared. Save this scene and calibrate Hand3DOKView in Game. Existing poses, events and other bindings were preserved.",rig);
        }
    }
}
