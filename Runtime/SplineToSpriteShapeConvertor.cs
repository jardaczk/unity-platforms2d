using UnityEngine;
using UnityEngine.Splines;
using U2D = UnityEngine.U2D;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Mirrors a Splines package spline into a SpriteShapeController spline, so a SpriteShape
	/// can visualize any spline-driven path (elevator rails, chains, ...). With Auto Update on,
	/// the SpriteShape follows spline edits live.
	/// </summary>
	[ExecuteAlways]
	[RequireComponent(typeof(U2D.SpriteShapeController))]
	public class SplineToSpriteShapeConvertor : MonoBehaviour
	{
		[SerializeField] SplineContainer sC;
		[SerializeField] U2D.SpriteShapeController ssc;
		[SerializeField] bool autoUpdate = false;
		[SerializeField] bool updateTangents = true;
		[SerializeField] bool updateIsClosedSpline = true;
		[SerializeField] bool disableShapeCorners = true;

		private void Reset()
		{
			ssc = GetComponent<U2D.SpriteShapeController>();
			sC = GetComponentInParent<SplineContainer>();
		}
		private void OnEnable() => Spline.Changed += SplineChanged;
		private void OnDisable() => Spline.Changed -= SplineChanged;
		private void SplineChanged(Spline spline, int arg2, SplineModification arg3)
		{
			if (sC != null && spline == sC.Spline && autoUpdate)
				UpdateSpriteShape();
		}
		public void UpdateSpriteShape()
		{
			if (ssc == null || sC == null || sC.Spline == null) return;
			int knotsCount = sC.Spline.Count;
			int sscPointsCount = ssc.spline.GetPointCount();
			for (int i = 0; i < knotsCount; i++)
			{
				Vector3 pointPos = sC.Spline[i].Position;
				if (i < sscPointsCount)
					ssc.spline.SetPosition(i, pointPos);
				else
					ssc.spline.InsertPointAt(i, pointPos);

				if (disableShapeCorners)
					ssc.spline.SetCorner(i, false);
				if (updateTangents)
				{
					ssc.spline.SetTangentMode(i, SplineTangent2U2DTangentMode(sC.Spline.GetTangentMode(i)));
					ssc.spline.SetLeftTangent(i, (Quaternion)sC.Spline[i].Rotation * (Vector3)sC.Spline[i].TangentIn);
					ssc.spline.SetRightTangent(i, (Quaternion)sC.Spline[i].Rotation * (Vector3)sC.Spline[i].TangentOut);
				}
			}
			// drop stale points left over after knots were removed from the source spline
			for (int i = ssc.spline.GetPointCount() - 1; i >= knotsCount; i--)
				ssc.spline.RemovePointAt(i);
			if (updateIsClosedSpline)
				ssc.spline.isOpenEnded = !sC.Spline.Closed;
		}
		public void ClearSpline()
		{
			if (ssc != null)
				ssc.spline.Clear();
		}
		U2D.ShapeTangentMode SplineTangent2U2DTangentMode(TangentMode tangentMode)
		{
			switch (tangentMode)
			{
				case TangentMode.AutoSmooth:
				case TangentMode.Mirrored:
				case TangentMode.Continuous:
					return U2D.ShapeTangentMode.Continuous;
				case TangentMode.Broken:
					return U2D.ShapeTangentMode.Broken;
				case TangentMode.Linear:
				default:
					return U2D.ShapeTangentMode.Linear;
			}
		}
	}
}
