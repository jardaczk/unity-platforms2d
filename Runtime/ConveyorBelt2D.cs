using UnityEngine;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Conveyor surface: dynamic rigidbodies resting on top are accelerated along the belt's
	/// local +X direction. Rotate the GameObject to make slopes; negative speed reverses the belt.
	/// </summary>
	[RequireComponent(typeof(Collider2D))]
	public class ConveyorBelt2D : MonoBehaviour
	{
		[SerializeField, Tooltip("Belt surface speed (units/second) along local +X. Negative reverses the direction.")]
		float speed = 2f;
		[SerializeField, Min(0f), Tooltip("How fast riders approach belt speed (units/second^2). 0 = instant.")]
		float acceleration = 20f;
		[SerializeField, Tooltip("Layers moved by the belt.")]
		LayerMask affectedLayers = ~0;

		public float Speed { get => speed; set => speed = value; }

		Collider2D beltCollider;

		void Awake() => beltCollider = GetComponent<Collider2D>();

		void OnCollisionStay2D(Collision2D collision)
		{
			var rider = collision.rigidbody;
			if (rider == null || rider.bodyType != RigidbodyType2D.Dynamic) return;
			if ((affectedLayers.value & (1 << collision.gameObject.layer)) == 0) return;

			// only bodies resting on the belt surface, not ones bumping into its side
			bool onTop = false;
			for (int i = 0; i < collision.contactCount; i++)
			{
				var contact = collision.GetContact(i);
				if (contact.point.y > beltCollider.bounds.center.y && Mathf.Abs(contact.normal.y) > 0.5f)
				{
					onTop = true;
					break;
				}
			}
			if (!onTop) return;

			Vector2 beltDirection = transform.right;
			float current = Vector2.Dot(rider.linearVelocity, beltDirection);
			float next = acceleration <= 0f ? speed : Mathf.MoveTowards(current, speed, acceleration * Time.fixedDeltaTime);
			rider.linearVelocity += beltDirection * (next - current);
		}

#if UNITY_EDITOR
		void OnDrawGizmosSelected()
		{
			var bounds = GetComponent<Collider2D>().bounds;
			Vector3 from = bounds.center + Vector3.up * (bounds.extents.y + 0.2f);
			Vector3 dir = transform.right * Mathf.Sign(speed == 0 ? 1 : speed);
			Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.9f);
			Gizmos.DrawLine(from - dir * 0.5f, from + dir * 0.5f);
			Gizmos.DrawLine(from + dir * 0.5f, from + dir * 0.25f + Vector3.up * 0.12f);
			Gizmos.DrawLine(from + dir * 0.5f, from + dir * 0.25f - Vector3.up * 0.12f);
		}
#endif
	}
}
