using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.U2D;

namespace DemonDragon.Platforms2D.Editor
{
	public static class ElevatorCreationMenu
	{
		const string DefaultProfileName = "ElevatorPathDefault";

		/// <summary>
		/// Generated objects go to the "Platforms" layer so they follow the project's
		/// collision matrix; falls back to Default when the project has no such layer.
		/// </summary>
		internal static int ResolvePlatformsLayer()
		{
			int layer = LayerMask.NameToLayer("Platform");
			if (layer < 0) layer = LayerMask.NameToLayer("Platforms");
			return layer >= 0 ? layer : 0;
		}

		internal static void SetLayerRecursively(GameObject go, int layer)
		{
			go.layer = layer;
			foreach (Transform child in go.transform)
				SetLayerRecursively(child.gameObject, layer);
		}

		[MenuItem("GameObject/2D Object/Elevator", false, 10)]
		static void CreateElevator(MenuCommand command)
		{
			var root = ObjectFactory.CreateGameObject("Elevator", typeof(SplineContainer), typeof(Elevator));
			GameObjectUtility.SetParentAndAlign(root, command.context as GameObject);
			if (command.context == null)
				PlaceAtSceneViewPivot(root);

			var container = root.GetComponent<SplineContainer>();
			container.Spline.Add(new BezierKnot(new float3(0f, 0f, 0f)), TangentMode.Linear);
			container.Spline.Add(new BezierKnot(new float3(0f, 5f, 0f)), TangentMode.Linear);

			var platformGo = CreatePlatform(root.transform);
			CreatePathVisualization(root.transform, container);

			var elevator = root.GetComponent<Elevator>();
			var so = new SerializedObject(elevator);
			so.FindProperty("splineContainer").objectReferenceValue = container;
			var platformsProp = so.FindProperty("platforms");
			platformsProp.arraySize = 1;
			platformsProp.GetArrayElementAtIndex(0).objectReferenceValue = platformGo.GetComponent<ElevatorPlatform>();
			var stopPoints = so.FindProperty("stopPoints");
			stopPoints.arraySize = 2;
			for (int i = 0; i < 2; i++)
			{
				var element = stopPoints.GetArrayElementAtIndex(i);
				element.FindPropertyRelative("id").intValue = i;
				element.FindPropertyRelative("StopTime").floatValue = 1f;
			}
			so.ApplyModifiedPropertiesWithoutUndo();

			elevator.DebugUpdate(); // places the platform onto the spline start

			SetLayerRecursively(root, ResolvePlatformsLayer());
			Undo.RegisterCreatedObjectUndo(root, "Create Elevator");
			Selection.activeGameObject = root;
		}

		static GameObject CreatePlatform(Transform parent)
		{
			var go = ObjectFactory.CreateGameObject("Platform",
				typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlatformEffector2D), typeof(ElevatorPlatform));
			go.transform.SetParent(parent, false);
			go.transform.localScale = new Vector3(2f, 0.25f, 1f);

			var renderer = go.GetComponent<SpriteRenderer>();
			renderer.sprite = LoadDefaultSquareSprite();

			var body = go.GetComponent<Rigidbody2D>();
			body.bodyType = RigidbodyType2D.Kinematic;
			body.useFullKinematicContacts = true;
			body.interpolation = RigidbodyInterpolation2D.Interpolate;

			// the collider is added before the sprite exists, so auto-fit gives a degenerate
			// size (0.0001) — size it explicitly to match the 1x1 Square sprite
			var collider = go.GetComponent<BoxCollider2D>();
			collider.size = Vector2.one;
			collider.offset = Vector2.zero;
			collider.usedByEffector = true;

			return go;
		}

		internal static GameObject CreatePathVisualization(Transform parent, SplineContainer container)
		{
			var go = ObjectFactory.CreateGameObject("PathVisualization",
				typeof(SpriteShapeController), typeof(SplineToSpriteShapeConvertor));
			go.transform.SetParent(parent, false);

			var controller = go.GetComponent<SpriteShapeController>();
			var profile = FindDefaultProfile();
			if (profile != null)
				controller.spriteShape = profile;
			else
				Debug.LogWarning($"Elevator: SpriteShape profile '{DefaultProfileName}' not found — assign one to PathVisualization manually.");

			var convertor = go.GetComponent<SplineToSpriteShapeConvertor>();
			var so = new SerializedObject(convertor);
			so.FindProperty("sC").objectReferenceValue = container;
			so.FindProperty("ssc").objectReferenceValue = controller;
			so.FindProperty("autoUpdate").boolValue = true;
			so.ApplyModifiedPropertiesWithoutUndo();

			convertor.UpdateSpriteShape();
			for (int i = 0; i < controller.spline.GetPointCount(); i++)
				controller.spline.SetHeight(i, 0.25f);

			// path renders behind the platform
			go.GetComponent<SpriteShapeRenderer>().sortingOrder = -1;
			return go;
		}

		// the package ships its own square sprite — sprites from com.unity.2d.sprite live in an
		// Editor folder and would be missing in player builds if scenes referenced them
		static readonly string[] SquareSpritePaths =
		{
			"Packages/eu.demondragon.platforms2d/Runtime/Defaults/Square.png",
			"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png",
			"Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/Square.png",
		};

		internal static Sprite LoadDefaultSquareSprite()
		{
			foreach (var path in SquareSpritePaths)
			{
				var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
				if (sprite != null) return sprite;
			}
			Debug.LogWarning("Elevator: default Square sprite not found — assign a sprite to Platform manually.");
			return null;
		}

		static SpriteShape FindDefaultProfile()
		{
			foreach (var guid in AssetDatabase.FindAssets($"{DefaultProfileName} t:SpriteShape"))
			{
				var profile = AssetDatabase.LoadAssetAtPath<SpriteShape>(AssetDatabase.GUIDToAssetPath(guid));
				if (profile != null) return profile;
			}
			return null;
		}

		static void PlaceAtSceneViewPivot(GameObject go)
		{
			var view = SceneView.lastActiveSceneView;
			if (view == null) return;
			var pivot = view.pivot;
			go.transform.position = new Vector3(pivot.x, pivot.y, 0f);
		}
	}
}
