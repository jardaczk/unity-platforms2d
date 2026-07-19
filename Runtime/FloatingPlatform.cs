using UnityEngine;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Hovering platform that bobs around its anchor position (the position it starts at).
	/// Purely kinematic — riders are carried by physics contact like on any moving platform.
	/// </summary>
	[RequireComponent(typeof(Rigidbody2D))]
	public class FloatingPlatform : MonoBehaviour
	{
		[SerializeField, Tooltip("Peak offset from the anchor position, per axis (units). (0, 0.25) = gentle vertical bob.")]
		Vector2 amplitude = new(0f, 0.25f);
		[SerializeField, Min(0.01f), Tooltip("Seconds for one full bob cycle.")]
		float period = 2f;
		[SerializeField, Range(0f, 1f), Tooltip("Phase shift (0..1) so neighbouring platforms don't bob in sync.")]
		float phase;

		Rigidbody2D body;
		Vector2 anchor;

		void Awake()
		{
			body = GetComponent<Rigidbody2D>();
			anchor = body.position;
		}

		void FixedUpdate()
		{
			float wave = Mathf.Sin((Time.time / period + phase) * 2f * Mathf.PI);
			body.MovePosition(anchor + amplitude * wave);
		}

#if UNITY_EDITOR
		void OnDrawGizmosSelected()
		{
			Vector2 center = Application.isPlaying ? anchor : (Vector2)transform.position;
			Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.8f);
			Gizmos.DrawLine(center - amplitude, center + amplitude);
			Gizmos.DrawWireSphere(center + amplitude, 0.06f);
			Gizmos.DrawWireSphere(center - amplitude, 0.06f);
		}
#endif
	}
}
