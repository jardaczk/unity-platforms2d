using UnityEngine;
using UnityEngine.Events;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Crumbling platform: when something lands on top it shakes for a moment, then drops
	/// under gravity and (optionally) respawns at its original spot after a delay.
	/// </summary>
	[RequireComponent(typeof(Rigidbody2D))]
	[RequireComponent(typeof(Collider2D))]
	public class FallingPlatform : MonoBehaviour
	{
		public enum FallState { Idle, Shaking, Falling }

		[SerializeField, Min(0f), Tooltip("Seconds of shaking before the platform drops.")]
		float fallDelay = 0.6f;
		[SerializeField, Min(0f), Tooltip("Horizontal shake amplitude (units) during the warning phase.")]
		float shakeAmplitude = 0.05f;
		[SerializeField, Min(0f), Tooltip("Gravity scale used while falling.")]
		float fallGravityScale = 2f;
		[SerializeField, Min(0f), Tooltip("Seconds after the drop until the platform respawns at its original spot. 0 = never respawn.")]
		float respawnDelay = 3f;
		[SerializeField, Tooltip("Layers that trigger the crumble by landing on top.")]
		LayerMask triggerLayers = ~0;

		[Header("Events")]
		public UnityEvent OnShakeStarted;
		public UnityEvent OnFell;
		public UnityEvent OnRespawned;

		public FallState State { get; private set; }

		Rigidbody2D body;
		Collider2D bodyCollider;
		Vector2 spawnPosition;
		float spawnRotation;
		float stateChangeTime;

		void Awake()
		{
			body = GetComponent<Rigidbody2D>();
			bodyCollider = GetComponent<Collider2D>();
			spawnPosition = body.position;
			spawnRotation = body.rotation;
		}

		void OnCollisionEnter2D(Collision2D collision)
		{
			if (State != FallState.Idle) return;
			if ((triggerLayers.value & (1 << collision.gameObject.layer)) == 0) return;
			for (int i = 0; i < collision.contactCount; i++)
			{
				var contact = collision.GetContact(i);
				// landed on top: contact sits above the platform centre on a mostly vertical surface
				if (contact.point.y > bodyCollider.bounds.center.y && Mathf.Abs(contact.normal.y) > 0.5f)
				{
					Crumble();
					return;
				}
			}
		}

		/// <summary>Start the shake-then-fall sequence manually (e.g. from a trigger or event).</summary>
		public void Crumble()
		{
			if (State != FallState.Idle) return;
			State = FallState.Shaking;
			stateChangeTime = Time.time;
			OnShakeStarted?.Invoke();
		}

		void FixedUpdate()
		{
			switch (State)
			{
				case FallState.Shaking:
					if (Time.time - stateChangeTime >= fallDelay)
					{
						Fall();
						break;
					}
					float shake = Mathf.Sin(Time.time * 40f) * shakeAmplitude;
					body.MovePosition(spawnPosition + new Vector2(shake, 0f));
					break;
				case FallState.Falling:
					if (respawnDelay > 0f && Time.time - stateChangeTime >= respawnDelay)
						Respawn();
					break;
			}
		}

		void Fall()
		{
			State = FallState.Falling;
			stateChangeTime = Time.time;
			body.position = spawnPosition;
			body.bodyType = RigidbodyType2D.Dynamic;
			body.gravityScale = fallGravityScale;
			OnFell?.Invoke();
		}

		/// <summary>Reset the platform to its original spot, ready to crumble again.</summary>
		public void Respawn()
		{
			State = FallState.Idle;
			body.bodyType = RigidbodyType2D.Kinematic;
			body.linearVelocity = Vector2.zero;
			body.angularVelocity = 0f;
			body.position = spawnPosition;
			body.rotation = spawnRotation;
			OnRespawned?.Invoke();
		}
	}
}
