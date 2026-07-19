using UnityEditor;
using UnityEngine;

namespace DemonDragon.Platforms2D.Editor
{
	[CustomEditor(typeof(SplineToSpriteShapeConvertor))]
	[CanEditMultipleObjects]
	public class SplineToSpriteShapeConvertorEditor : UnityEditor.Editor
	{
		public override void OnInspectorGUI()
		{
			var script = (SplineToSpriteShapeConvertor)target;
			base.OnInspectorGUI();
			if (GUILayout.Button("Generate/Update SpriteShape"))
				script.UpdateSpriteShape();
			GUILayout.Space(10);
			if (GUILayout.Button("Clear SpriteShape"))
				script.ClearSpline();
		}
	}
}
