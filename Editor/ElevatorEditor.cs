using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.Splines;
using UnityEngine;
using UnityEngine.Splines;

namespace DemonDragon.Platforms2D.Editor
{
	[CustomEditor(typeof(Elevator))]
	[CanEditMultipleObjects]
	public class ElevatorEditor : UnityEditor.Editor
	{
		float previewT;

		void OnEnable() => previewT = serializedObject.FindProperty("startPos").floatValue;

		public override void OnInspectorGUI()
		{
			var script = (Elevator)target;

			if (Application.isPlaying && targets.Length == 1)
				EditorGUILayout.LabelField("State", script.State.ToString(), EditorStyles.boldLabel);

			EditorGUI.BeginChangeCheck();
			base.OnInspectorGUI();
			if (EditorGUI.EndChangeCheck())
				script.DebugUpdate();

			DrawValidation();

			if (!Application.isPlaying && targets.Length == 1)
			{
				DrawTools(script);

				EditorGUILayout.Space();
				EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
				EditorGUI.BeginChangeCheck();
				float newT = EditorGUILayout.Slider("Position", previewT, 0f, 1f);
				if (EditorGUI.EndChangeCheck())
				{
					previewT = newT;
					script.SetPreviewPosition(previewT);
				}
				EditorGUILayout.HelpBox("Drag the slider to ride the elevator along its spline. Click the sphere handles in the Scene view to toggle stop points on spline knots.", MessageType.Info);
				if (GUILayout.Button("Reset To Start"))
				{
					script.Init();
					previewT = serializedObject.FindProperty("startPos").floatValue;
				}
			}
		}

		void DrawTools(Elevator script)
		{
			EditorGUILayout.Space();
			EditorGUILayout.LabelField("Tools", EditorStyles.boldLabel);

			// toggle between the Splines tool context (knot editing) and the default GameObject tools
			bool splineEditing = ToolManager.activeContextType == typeof(SplineToolContext);
			bool wantSplineEditing = GUILayout.Toggle(splineEditing, "Edit Spline Path", "Button");
			if (wantSplineEditing != splineEditing)
			{
				if (wantSplineEditing)
					ToolManager.SetActiveContext<SplineToolContext>();
				else
					ToolManager.SetActiveContext<GameObjectToolContext>();
				SceneView.RepaintAll();
			}

			bool hasPath = script.GetComponentInChildren<SplineToSpriteShapeConvertor>(true) != null;
			using (new EditorGUI.DisabledScope(hasPath))
				if (GUILayout.Button(hasPath ? "Generate PathVisualization (already present)" : "Generate PathVisualization"))
				{
					var container = script.GetComponent<SplineContainer>();
					if (container != null)
						ElevatorCreationMenu.CreatePathVisualization(script.transform, container);
				}

			EditorGUILayout.BeginHorizontal();
			if (GUILayout.Button("Add Platform"))
				AddPlatform(script);
			using (new EditorGUI.DisabledScope(serializedObject.FindProperty("platforms").arraySize < 2))
				if (GUILayout.Button("Distribute Evenly"))
					DistributePlatforms(script);
			EditorGUILayout.EndHorizontal();
		}

		void AddPlatform(Elevator script)
		{
			var platformsProp = serializedObject.FindProperty("platforms");
			var lead = platformsProp.arraySize > 0
				? platformsProp.GetArrayElementAtIndex(0).objectReferenceValue as ElevatorPlatform
				: null;
			if (lead == null)
			{
				Debug.LogWarning("Elevator: assign a lead platform (element 0) first — Add Platform clones it.");
				return;
			}

			var clone = Instantiate(lead.gameObject, script.transform);
			clone.name = GameObjectUtility.GetUniqueNameForSibling(script.transform, lead.gameObject.name);
			Undo.RegisterCreatedObjectUndo(clone, "Add Platform");

			int index = platformsProp.arraySize;
			platformsProp.InsertArrayElementAtIndex(index);
			platformsProp.GetArrayElementAtIndex(index).objectReferenceValue = clone.GetComponent<ElevatorPlatform>();
			serializedObject.ApplyModifiedProperties();

			DistributePlatforms(script);
		}

		void DistributePlatforms(Elevator script)
		{
			var platformsProp = serializedObject.FindProperty("platforms");
			int count = platformsProp.arraySize;
			for (int i = 0; i < count; i++)
			{
				var p = platformsProp.GetArrayElementAtIndex(i).objectReferenceValue as ElevatorPlatform;
				if (p == null) continue;
				Undo.RecordObject(p, "Distribute Platforms");
				// lead platform stays at offset 0, the rest fill the path evenly
				p.offset = (float)i / count;
			}
			script.DebugUpdate();
		}

		void DrawValidation()
		{
			var platformsProp = serializedObject.FindProperty("platforms");
			bool anyPlatform = false;
			for (int i = 0; i < platformsProp.arraySize; i++)
				if (platformsProp.GetArrayElementAtIndex(i).objectReferenceValue != null)
				{
					anyPlatform = true;
					break;
				}
			if (!anyPlatform)
				EditorGUILayout.HelpBox("No platform assigned — the elevator has nothing to move.", MessageType.Warning);

			float min = serializedObject.FindProperty("minSpeed").floatValue;
			float max = serializedObject.FindProperty("maxSpeed").floatValue;
			if (min > max)
				EditorGUILayout.HelpBox("Min Speed is greater than Max Speed.", MessageType.Warning);
			if (max <= 0f)
				EditorGUILayout.HelpBox("Max Speed must be positive for the elevator to move.", MessageType.Warning);

			if (platformsProp.arraySize > 1 &&
			    serializedObject.FindProperty("looping").enumValueIndex != (int)Elevator.LoopType.Loop)
				EditorGUILayout.HelpBox("Platform offsets wrap around the path end only in Loop mode (paternoster). In None/PingPong they clamp at the path ends.", MessageType.Info);
		}

		void OnSceneGUI()
		{
			// while the Splines tool context is active the user is editing knots/tangents —
			// our clickable stop-point handles would steal those clicks, so hide them
			if (ToolManager.activeContextType == typeof(SplineToolContext)) return;

			var script = (Elevator)target;
			var container = script.GetComponent<SplineContainer>();
			if (container == null || container.Spline == null) return;
			var spline = container.Spline;

			// serializedObject is not allowed inside OnSceneGUI (Unity 6) — use a local one
			var so = new SerializedObject(script);
			so.Update();
			var stopPointsProp = so.FindProperty("stopPoints");

			for (int knot = 0; knot < spline.Count; knot++)
			{
				Vector3 world = container.transform.TransformPoint(spline[knot].Position);
				int index = FindStopPointIndex(stopPointsProp, knot);
				bool isStop = index >= 0;
				float size = HandleUtility.GetHandleSize(world) * (isStop ? 0.2f : 0.12f);

				Handles.color = isStop ? new Color(1f, 0.85f, 0.1f) : new Color(1f, 1f, 1f, 0.35f);
				if (Handles.Button(world, Quaternion.identity, size, size * 1.6f, Handles.SphereHandleCap))
				{
					if (isStop)
						stopPointsProp.DeleteArrayElementAtIndex(index);
					else
					{
						int n = stopPointsProp.arraySize;
						stopPointsProp.InsertArrayElementAtIndex(n);
						var element = stopPointsProp.GetArrayElementAtIndex(n);
						element.FindPropertyRelative("id").intValue = knot;
						element.FindPropertyRelative("StopTime").floatValue = 1f;
					}
					so.ApplyModifiedProperties();
					script.DebugUpdate();
					continue;
				}

				if (isStop)
				{
					float stopTime = stopPointsProp.GetArrayElementAtIndex(index).FindPropertyRelative("StopTime").floatValue;
					Handles.Label(world + Vector3.up * size * 2f, $"Stop @ knot {knot} ({stopTime:0.#}s)");
				}
			}
		}

		static int FindStopPointIndex(SerializedProperty stopPointsProp, int knotId)
		{
			for (int i = 0; i < stopPointsProp.arraySize; i++)
				if (stopPointsProp.GetArrayElementAtIndex(i).FindPropertyRelative("id").intValue == knotId)
					return i;
			return -1;
		}
	}

	[CustomPropertyDrawer(typeof(Elevator.StopPoint))]
	public class ElevatorStopPointDrawer : PropertyDrawer
	{
		public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
		{
			EditorGUI.BeginProperty(rect, label, property);
			rect.height = EditorGUIUtility.singleLineHeight;
			float half = rect.width / 2f;
			var left = new Rect(rect.x, rect.y, half - 4, rect.height);
			var right = new Rect(rect.x + half, rect.y, half, rect.height);
			float prevLabelWidth = EditorGUIUtility.labelWidth;
			EditorGUIUtility.labelWidth = 40;
			EditorGUI.PropertyField(left, property.FindPropertyRelative("id"), new GUIContent("Knot"));
			EditorGUIUtility.labelWidth = 60;
			EditorGUI.PropertyField(right, property.FindPropertyRelative("StopTime"), new GUIContent("Stop [s]"));
			EditorGUIUtility.labelWidth = prevLabelWidth;
			EditorGUI.EndProperty();
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
			=> EditorGUIUtility.singleLineHeight;
	}

	/// <summary>
	/// Draws ElevatorPlatform references as [object field | offset slider] on one line,
	/// so offsets are tunable directly in the Elevator's Platforms list without selecting each platform.
	/// </summary>
	[CustomPropertyDrawer(typeof(ElevatorPlatform), true)]
	public class ElevatorPlatformRefDrawer : PropertyDrawer
	{
		public override void OnGUI(Rect rect, SerializedProperty property, GUIContent label)
		{
			EditorGUI.BeginProperty(rect, label, property);
			rect.height = EditorGUIUtility.singleLineHeight;

			var target = property.objectReferenceValue as ElevatorPlatform;
			float sliderWidth = target != null ? rect.width * 0.45f : 0f;
			var objRect = new Rect(rect.x, rect.y, rect.width - sliderWidth - (target != null ? 4 : 0), rect.height);
			EditorGUI.ObjectField(objRect, property, GUIContent.none);

			if (target != null)
			{
				var sliderRect = new Rect(rect.x + rect.width - sliderWidth, rect.y, sliderWidth, rect.height);
				var so = new SerializedObject(target);
				so.Update();
				float prevLabelWidth = EditorGUIUtility.labelWidth;
				EditorGUIUtility.labelWidth = 42;
				EditorGUI.PropertyField(sliderRect, so.FindProperty("offset"), new GUIContent("Offset"));
				EditorGUIUtility.labelWidth = prevLabelWidth;
				so.ApplyModifiedProperties(); // triggers ElevatorPlatform.OnValidate -> live reposition
			}

			EditorGUI.EndProperty();
		}

		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
			=> EditorGUIUtility.singleLineHeight;
	}
}
