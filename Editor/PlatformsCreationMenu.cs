using UnityEditor;
using UnityEngine;

namespace DemonDragon.Platforms2D.Editor
{
	public static class PlatformsCreationMenu
	{
		[MenuItem("GameObject/2D Object/Floating Platform", false, 11)]
		static void CreateFloatingPlatform(MenuCommand command)
		{
			var go = CreateSpritePlatform("FloatingPlatform", new Vector3(2f, 0.25f, 1f), withEffector: true);
			go.AddComponent<FloatingPlatform>();
			Finish(go, command, "Create Floating Platform");
		}

		[MenuItem("GameObject/2D Object/Falling Platform", false, 12)]
		static void CreateFallingPlatform(MenuCommand command)
		{
			var go = CreateSpritePlatform("FallingPlatform", new Vector3(2f, 0.25f, 1f), withEffector: true);
			go.AddComponent<FallingPlatform>();
			Finish(go, command, "Create Falling Platform");
		}

		[MenuItem("GameObject/2D Object/Conveyor Belt", false, 13)]
		static void CreateConveyorBelt(MenuCommand command)
		{
			// solid static surface — no rigidbody, no one-way effector
			var go = ObjectFactory.CreateGameObject("ConveyorBelt", typeof(SpriteRenderer), typeof(BoxCollider2D));
			go.transform.localScale = new Vector3(4f, 0.25f, 1f);
			go.GetComponent<SpriteRenderer>().sprite = ElevatorCreationMenu.LoadDefaultSquareSprite();
			var collider = go.GetComponent<BoxCollider2D>();
			collider.size = Vector2.one;
			collider.offset = Vector2.zero;
			go.AddComponent<ConveyorBelt2D>();
			Finish(go, command, "Create Conveyor Belt");
		}

		[MenuItem("GameObject/2D Object/Swing Platform", false, 14)]
		static void CreateSwingPlatform(MenuCommand command)
		{
			var root = ObjectFactory.CreateGameObject("SwingPlatform", typeof(SwingPlatform));
			var platformGo = CreateSpritePlatform("Platform", new Vector3(2f, 0.25f, 1f), withEffector: true);
			platformGo.transform.SetParent(root.transform, false);
			platformGo.transform.localPosition = new Vector3(0f, -3f, 0f);

			var swing = root.GetComponent<SwingPlatform>();
			var so = new SerializedObject(swing);
			so.FindProperty("platform").objectReferenceValue = platformGo.GetComponent<Rigidbody2D>();
			so.ApplyModifiedPropertiesWithoutUndo();

			Finish(root, command, "Create Swing Platform");
		}

		static GameObject CreateSpritePlatform(string name, Vector3 scale, bool withEffector)
		{
			var go = withEffector
				? ObjectFactory.CreateGameObject(name, typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlatformEffector2D))
				: ObjectFactory.CreateGameObject(name, typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(BoxCollider2D));
			go.transform.localScale = scale;

			go.GetComponent<SpriteRenderer>().sprite = ElevatorCreationMenu.LoadDefaultSquareSprite();

			var body = go.GetComponent<Rigidbody2D>();
			body.bodyType = RigidbodyType2D.Kinematic;
			body.useFullKinematicContacts = true;
			body.interpolation = RigidbodyInterpolation2D.Interpolate;

			// collider is created before the sprite exists — size it explicitly (see ElevatorCreationMenu)
			var collider = go.GetComponent<BoxCollider2D>();
			collider.size = Vector2.one;
			collider.offset = Vector2.zero;
			collider.usedByEffector = withEffector;

			return go;
		}

		static void Finish(GameObject go, MenuCommand command, string undoName)
		{
			ElevatorCreationMenu.SetLayerRecursively(go, ElevatorCreationMenu.ResolvePlatformsLayer());
			GameObjectUtility.SetParentAndAlign(go, command.context as GameObject);
			if (command.context == null)
			{
				var view = SceneView.lastActiveSceneView;
				if (view != null)
					go.transform.position = new Vector3(view.pivot.x, view.pivot.y, 0f);
			}
			Undo.RegisterCreatedObjectUndo(go, undoName);
			Selection.activeGameObject = go;
		}
	}
}
