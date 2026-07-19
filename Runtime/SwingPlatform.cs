using UnityEngine;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Pendulum platform: swings the assigned platform rigidbody on an arc around this
	/// transform (the pivot). Kinematic and deterministic — no joints involved, so the
	/// swing keeps its rhythm no matter what lands on it.
	/// </summary>
	[ExecuteAlways]
	public class SwingPlatform : MonoBehaviour
	{
		[SerializeField, Tooltip("Platform rigidbody carried on the arc.")]
		Rigidbody2D platform;
		[SerializeField, Min(0.01f), Tooltip("Arc radius — distance from the pivot to the platform (units).")]
		float radius = 3f;
		[SerializeField, Range(0f, 180f), Tooltip("Swing half-angle in degrees (45 = swings 45° to each side).")]
		float amplitude = 45f;
		[SerializeField, Min(0.01f), Tooltip("Seconds for one full swing there and back.")]
		float period = 3f;
		[SerializeField, Range(0f, 1f), Tooltip("Phase shift (0..1) so neighbouring swings don't move in sync.")]
		float phase;
		[SerializeField, Tooltip("Tilt the platform so it stays perpendicular to the (virtual) rope.")]
		bool rotateWithSwing;

		// -90° = hanging straight down from the pivot
		float AngleAt(float time) => -90f + amplitude * Mathf.Sin((time / period + phase) * 2f * Mathf.PI);

		Vector2 PositionAt(float angleDeg)
		{
			float rad = angleDeg * Mathf.Deg2Rad;
			return (Vector2)transform.position + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
		}

		void FixedUpdate()
		{
			if (!Application.isPlaying || platform == null) return;
			float angle = AngleAt(Time.time);
			platform.MovePosition(PositionAt(angle));
			if (rotateWithSwing)
				platform.MoveRotation(angle + 90f);
		}

#if UNITY_EDITOR
		// edit-mode preview: park the platform at its start-of-play position
		void Update()
		{
			if (Application.isPlaying || platform == null) return;
			float angle = AngleAt(0f);
			platform.transform.position = PositionAt(angle);
			if (rotateWithSwing)
				platform.transform.rotation = Quaternion.Euler(0f, 0f, angle + 90f);
		}

		void OnDrawGizmosSelected()
		{
			Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
			const int segments = 24;
			Vector3 prev = PositionAt(AngleAt(0f) - 0f);
			float from = -90f - amplitude, to = -90f + amplitude;
			prev = PositionAt(from);
			for (int i = 1; i <= segments; i++)
			{
				Vector3 next = PositionAt(Mathf.Lerp(from, to, (float)i / segments));
				Gizmos.DrawLine(prev, next);
				prev = next;
			}
			Gizmos.DrawLine(transform.position, PositionAt(-90f));
			Gizmos.DrawWireSphere(transform.position, 0.08f);
		}
#endif
	}
}
