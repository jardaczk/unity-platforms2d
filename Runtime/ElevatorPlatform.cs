using UnityEngine;
using UnityEngine.Serialization;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Lightweight platform marker for Elevator. Holds the rigidbody reference and the platform's
	/// offset along the path — all movement logic stays in Elevator (the orchestrator).
	/// </summary>
	[RequireComponent(typeof(Rigidbody2D))]
	public class ElevatorPlatform : MonoBehaviour
	{
		[Tooltip("Offset along the elevator path (normalized 0..1) relative to the lead platform. In Loop mode the offset wraps around the path end.")]
		[Range(0f, 1f), FormerlySerializedAs("offsetT")] public float offset;

		Rigidbody2D body;
		public Rigidbody2D Body => body != null ? body : body = GetComponent<Rigidbody2D>();

		/// <summary>Last normalized path position, maintained by Elevator to detect wrap-around teleports.</summary>
		public float LastT { get; set; }

#if UNITY_EDITOR
		// live-update the platform position while the level designer drags Offset in the inspector
		void OnValidate()
		{
			if (Application.isPlaying) return;
			// changing other objects directly inside OnValidate is unsafe — defer one editor tick
			UnityEditor.EditorApplication.delayCall += () =>
			{
				if (this == null) return;
				var elevator = GetComponentInParent<Elevator>();
				if (elevator != null)
					elevator.DebugUpdate();
			};
		}
#endif
	}
}
