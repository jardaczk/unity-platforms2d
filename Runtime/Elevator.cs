using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.Splines;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Spline-driven 2D elevator / moving platform. Orchestrates one or more
	/// <see cref="ElevatorPlatform"/> cabins along a SplineContainer path with stop points,
	/// speed ramps, looping modes (incl. paternoster) and UnityEvents.
	/// </summary>
	[ExecuteAlways]
	[SelectionBase]
	[RequireComponent(typeof(SplineContainer))]
	public class Elevator : MonoBehaviour
	{
		public enum LoopType { None, PingPong, Loop }
		public enum ElevatorState { Idle, Moving, Waiting }

		[SerializeField, FormerlySerializedAs("isEnabled")] bool playOnStart = true;
		[SerializeField, FormerlySerializedAs("IsReverseMovement")] bool isReverseMovement;
		[SerializeField][Range(0f, 1f)] float startPos;
		[SerializeField] float maxSpeed = 3;
		[SerializeField] float minSpeed = 0.1f;
		[SerializeField, FormerlySerializedAs("sC")] SplineContainer splineContainer;
		[SerializeField, FormerlySerializedAs("cabins"), Tooltip("Platforms riding the path. Element 0 is the lead platform (keep its offset at 0) — stop points and targets relate to it. More platforms make a paternoster.")]
		ElevatorPlatform[] platforms = Array.Empty<ElevatorPlatform>();
		// pre-unification data (single Rigidbody2D reference) — migrated into `platforms` by Init()
		[SerializeField, HideInInspector, FormerlySerializedAs("platform")] Rigidbody2D legacyPlatform;
		[SerializeField] LoopType looping = LoopType.PingPong;
		[SerializeField][Range(0f, 2f)] float smoothDistance = 0.5f;
		[SerializeField, Tooltip("Speed ramp near a stop. X = normalized distance within Smooth Distance, Y = blend between Min Speed (0) and Max Speed (1). Linear curve = constant acceleration.")]
		AnimationCurve speedRamp = AnimationCurve.Linear(0, 0, 1, 1);
		[SerializeField] StopPoint[] stopPoints = Array.Empty<StopPoint>();

		[Header("Events")]
		public UnityEvent<StopPoint> OnStopPointReached;
		public UnityEvent OnEndReached;
		public UnityEvent OnDeparted;

		// cached in Init() so hot paths never query the spline
		float length;
		float maxSpeedT, minSpeedT;

		float posT;
		// null = no ramp reference, run at full speed (used by Loop mode without stop points)
		float? targetT, rampStartT;
		float pauseTimeout;
		// one-shot travel started by a MoveTo* call: go Idle on arrival instead of continuing
		bool stopAtTarget;

		public ElevatorState State { get; private set; } = ElevatorState.Idle;
		public bool IsMoving => State == ElevatorState.Moving;
		public float Direction => isReverseMovement ? -1 : 1;
		public float SpeedM => State == ElevatorState.Moving ? SpeedT * length : 0f;
		public float SignedSpeedM => SpeedM * Direction;
		float SpeedT { get; set; }
		StopPoint ActiveTargetPoint { get; set; }
		bool HasStopPointAtSplineEnd { get; set; }

		public float MaxSpeed
		{
			get => maxSpeed;
			set
			{
				maxSpeed = value;
				maxSpeedT = length > 0f ? maxSpeed / length : 0f;
			}
		}
		public float MinSpeed
		{
			get => minSpeed;
			set
			{
				minSpeed = value;
				minSpeedT = length > 0f ? minSpeed / length : 0f;
			}
		}

		/// <summary>Travel directly to the spline start and stay there. Intermediate stop pauses are skipped.</summary>
		public void MoveToStartAndStop() => MoveToNormalized(0f);
		/// <summary>Travel directly to the spline end and stay there. Intermediate stop pauses are skipped.</summary>
		public void MoveToEndAndStop() => MoveToNormalized(1f);
		/// <summary>Travel directly to the given stop point (index into the Stop Points list) and stay there.</summary>
		public void MoveToStopPoint(int stopPointIndex)
		{
			if (stopPointIndex < 0 || stopPointIndex >= stopPoints.Length) return;
			MoveTo(stopPoints[stopPointIndex].PositionT, stopPoints[stopPointIndex]);
		}
		/// <summary>Travel directly to the given spline knot and stay there.</summary>
		public void MoveToKnot(int knotId)
		{
			if (splineContainer == null || knotId < 0 || knotId >= splineContainer.Spline.Count) return;
			float t = splineContainer.Spline.ConvertIndexUnit(knotId, PathIndexUnit.Knot, PathIndexUnit.Normalized);
			MoveTo(t, FindStopPointAt(t));
		}
		/// <summary>Travel directly to a normalized spline position (0..1) and stay there.</summary>
		public void MoveToNormalized(float t)
		{
			t = Mathf.Clamp01(t);
			MoveTo(t, FindStopPointAt(t));
		}

		/// <summary>Pause movement. Resume() continues where it left off.</summary>
		public void Stop() => State = ElevatorState.Idle;
		/// <summary>Continue movement after Stop() or after reaching an end in LoopType.None.</summary>
		public void Resume()
		{
			if (State != ElevatorState.Idle) return;
			if (targetT == null) SetNewTarget();
			State = ElevatorState.Moving;
			OnDeparted?.Invoke();
		}

		void MoveTo(float t, StopPoint point)
		{
			if (Mathf.Approximately(t, posT))
			{
				State = ElevatorState.Idle;
				return;
			}
			bool wasStationary = State != ElevatorState.Moving;
			isReverseMovement = t < posT;
			ActiveTargetPoint = point;
			targetT = t;
			rampStartT = posT;
			stopAtTarget = true;
			pauseTimeout = 0;
			State = ElevatorState.Moving;
			if (wasStationary)
				OnDeparted?.Invoke();
		}

		StopPoint FindStopPointAt(float t)
		{
			foreach (var stopPoint in stopPoints)
				if (Mathf.Approximately(stopPoint.PositionT, t))
					return stopPoint;
			return null;
		}

		private void Awake() => Init();
		private void Start()
		{
			if (!Application.isPlaying) return;
			SetNewTarget();
			State = playOnStart ? ElevatorState.Moving : ElevatorState.Idle;
		}

		public void Init()
		{
			MigrateLegacyPlatform();
			if (splineContainer == null)
				splineContainer = GetComponent<SplineContainer>();
			if (splineContainer == null || splineContainer.Spline == null || splineContainer.Spline.Count < 2)
				return;
			length = splineContainer.Spline.GetLength();
			MaxSpeed = maxSpeed;
			MinSpeed = minSpeed;
			InitStopPoints();
			HasStopPointAtSplineEnd = CheckStopPointAtSplineEnd();
			posT = startPos;
			PlacePlatformsInstant();
		}

		// upgrades data saved before the platforms unification: wraps the old Rigidbody2D
		// reference in an ElevatorPlatform component and lists it as the lead platform
		void MigrateLegacyPlatform()
		{
			if (legacyPlatform == null) return;
			var lead = legacyPlatform.GetComponent<ElevatorPlatform>();
			if (lead == null)
				lead = legacyPlatform.gameObject.AddComponent<ElevatorPlatform>();
			if (Array.IndexOf(platforms, lead) < 0)
			{
				var upgraded = new ElevatorPlatform[platforms.Length + 1];
				upgraded[0] = lead;
				Array.Copy(platforms, 0, upgraded, 1, platforms.Length);
				platforms = upgraded;
			}
			legacyPlatform = null;
		}

		// edit-mode / init placement via transforms (physics not involved)
		void PlacePlatformsInstant()
		{
			foreach (var p in platforms)
			{
				if (p == null) continue;
				float t = PlatformT(p.offset);
				p.transform.position = WorldPosition(t);
				p.LastT = t;
			}
		}

		void SetPause(float time) => pauseTimeout = Time.time + time;
		Vector3 WorldPosition(float t) => splineContainer.transform.TransformPoint(splineContainer.Spline.EvaluatePosition(t));

		private void FixedUpdate()
		{
			if (!Application.isPlaying) return;
			switch (State)
			{
				case ElevatorState.Idle:
					return;
				case ElevatorState.Waiting:
					if (Time.time < pauseTimeout) return;
					State = ElevatorState.Moving;
					OnDeparted?.Invoke();
					break;
			}
			Move();
		}

		void Move()
		{
			SpeedT = SolveSpeed();
			posT += Time.fixedDeltaTime * SpeedT * Direction;
			bool arrived = IsTargetReached();
			if (arrived)
				posT = Mathf.Clamp01(targetT.Value); // snap exactly onto the stop, never overshoot
			SolveLooping();
			MovePlatforms();
			if (arrived)
				OnTargetReached();
		}

		void OnTargetReached()
		{
			var reachedPoint = ActiveTargetPoint;
			if (stopAtTarget)
			{
				stopAtTarget = false;
				targetT = null;
				State = ElevatorState.Idle;
				if (reachedPoint != null)
					OnStopPointReached?.Invoke(reachedPoint);
				return;
			}
			if (reachedPoint != null)
			{
				SetPause(reachedPoint.StopTime);
				if (State == ElevatorState.Moving)
					State = ElevatorState.Waiting;
				OnStopPointReached?.Invoke(reachedPoint);
			}
			if (State != ElevatorState.Idle && !IsSplineStartPosition && !IsSplineEndPosition)
				SetNewTarget();
		}

		bool IsTargetReached()
		{
			if (!targetT.HasValue) return false;
			return isReverseMovement ? posT <= targetT.Value : posT >= targetT.Value;
		}

		float SolveSpeed()
		{
			float speedStart = rampStartT.HasValue ? SpeedFromDistance(DistanceM(rampStartT.Value)) : maxSpeedT;
			float speedTarget = targetT.HasValue ? SpeedFromDistance(DistanceM(targetT.Value)) : maxSpeedT;
			return Mathf.Min(speedStart, speedTarget);
		}

		float DistanceM(float t) => Mathf.Abs(posT - t) * length;

		float SpeedFromDistance(float distance)
		{
			if (smoothDistance <= 0f || distance >= smoothDistance) return maxSpeedT;
			float blend = speedRamp != null && speedRamp.length > 0
				? Mathf.Clamp01(speedRamp.Evaluate(distance / smoothDistance))
				: distance / smoothDistance;
			return Mathf.Lerp(minSpeedT, maxSpeedT, blend);
		}

		void SetNewTarget(bool includeThisPos = false)
		{
			switch (looping)
			{
				case LoopType.None:
				case LoopType.PingPong:
					ActiveTargetPoint = isReverseMovement ? GetPrevStopPoint(includeThisPos) : GetNextStopPoint(includeThisPos);
					targetT = ActiveTargetPoint?.PositionT ?? (isReverseMovement ? 0f : 1f);
					rampStartT = posT;
					break;
				case LoopType.Loop:
					var nextStopPoint = isReverseMovement ? GetPrevStopPoint() : GetNextStopPoint();
					rampStartT = ActiveTargetPoint != null ? posT : (float?)null;
					targetT = nextStopPoint?.PositionT;
					ActiveTargetPoint = nextStopPoint;
					break;
			}
		}

		StopPoint GetNextStopPoint(bool includeThisPos = false)
		{
			float t = 1f;
			StopPoint result = null;
			foreach (var stopPoint in stopPoints)
				if (stopPoint.PositionT <= t && (stopPoint.PositionT > posT || (stopPoint.PositionT == posT && includeThisPos)))
				{
					t = stopPoint.PositionT;
					result = stopPoint;
				}
			return result;
		}

		StopPoint GetPrevStopPoint(bool includeThisPos = false)
		{
			float t = 0f;
			StopPoint result = null;
			foreach (var stopPoint in stopPoints)
				if (stopPoint.PositionT >= t && (stopPoint.PositionT < posT || (stopPoint.PositionT == posT && includeThisPos)))
				{
					t = stopPoint.PositionT;
					result = stopPoint;
				}
			return result;
		}

		void SolveLooping()
		{
			bool atStart = IsSplineStartPosition;
			bool atEnd = IsSplineEndPosition;
			if (!atStart && !atEnd) return;

			switch (looping)
			{
				case LoopType.None:
					posT = splineContainer.Spline.Closed ? (atStart ? 1f : 0f) : Mathf.Clamp01(posT);
					isReverseMovement = splineContainer.Spline.Closed ? false : !isReverseMovement;
					State = ElevatorState.Idle;
					SetNewTarget(true);
					OnEndReached?.Invoke();
					break;
				case LoopType.PingPong:
					posT = Mathf.Clamp01(posT);
					isReverseMovement = !isReverseMovement;
					SetNewTarget(true);
					break;
				case LoopType.Loop:
					TeleportTo(atStart ? 1f : 0f);
					SetNewTargetInLoop();
					break;
			}
		}

		// MovePlatforms detects the resulting jump per platform and turns it into a teleport
		void TeleportTo(float t) => posT = t;

		// platforms ride at (posT + offset); in Loop mode the offset wraps around the path end
		float PlatformT(float offset) => looping == LoopType.Loop
			? Mathf.Repeat(posT + offset, 1f)
			: Mathf.Clamp01(posT + offset);

		void MovePlatforms()
		{
			foreach (var p in platforms)
			{
				if (p == null || p.Body == null) continue;
				float t = PlatformT(p.offset);
				var pos = WorldPosition(t);
				// a wrap-around is a teleport — MovePosition would sweep the platform across the level
				if (Mathf.Abs(t - p.LastT) > 0.5f)
					p.Body.position = pos;
				else
					p.Body.MovePosition(pos);
				p.LastT = t;
			}
		}

		void SetNewTargetInLoop()
		{
			rampStartT = HasStopPointAtSplineEnd ? posT : (float?)null;
			ActiveTargetPoint = isReverseMovement ? GetPrevStopPoint() : GetNextStopPoint();
			targetT = ActiveTargetPoint?.PositionT;
		}

		bool CheckStopPointAtSplineEnd()
		{
			foreach (var stopPoint in stopPoints)
				if (stopPoint.PositionT == 0f || stopPoint.PositionT == 1f) return true;
			return false;
		}

		void InitStopPoints()
		{
			int knotsCount = splineContainer.Spline.Count;
			foreach (var stopPoint in stopPoints)
			{
				stopPoint.id = Mathf.Clamp(stopPoint.id, 0, knotsCount - 1);
				stopPoint.PositionT = splineContainer.Spline.ConvertIndexUnit(stopPoint.id, PathIndexUnit.Knot, PathIndexUnit.Normalized);
				stopPoint.Position = splineContainer.Spline[stopPoint.id].Position;
			}
		}

		bool IsSplineStartPosition => posT <= 0f && isReverseMovement;
		bool IsSplineEndPosition => posT >= 1f && !isReverseMovement;

		[Serializable]
		public class StopPoint
		{
			public int id;
			public float StopTime = 1;
			public float PositionT { get; set; }
			public Vector3 Position { get; set; }
		}

#if UNITY_EDITOR
		// editor-only helpers used by ElevatorEditor (Editor/ElevatorEditor.cs)
		public void DebugUpdate()
		{
			if (!Application.isPlaying)
				Init();
		}
		public void SetPreviewPosition(float t)
		{
			if (Application.isPlaying || splineContainer == null) return;
			posT = Mathf.Clamp01(t);
			PlacePlatformsInstant();
		}

		static readonly Color debugCubeColor = new(1, 1, 0, 0.1f);
		private void OnDrawGizmosSelected()
		{
			if (stopPoints.Length == 0 || splineContainer == null) return;
			// size the stop marker from the platform collider so it fits any elevator
			Vector3 size = new(2f, 0.5f, 0.1f);
			Vector3 offset = new(0, -0.25f, 0);
			var lead = platforms.Length > 0 ? platforms[0] : null;
			if (lead != null && lead.TryGetComponent(out BoxCollider2D box))
			{
				var scale = lead.transform.lossyScale;
				size = new Vector3(box.size.x * scale.x, box.size.y * scale.y, 0.1f);
				offset = Vector3.zero;
			}
			Gizmos.color = debugCubeColor;
			foreach (var stopPoint in stopPoints)
				Gizmos.DrawCube(splineContainer.transform.TransformPoint(stopPoint.Position) + offset, size);
		}
		private void OnEnable() => Spline.Changed += SplineChanged;
		private void OnDisable() => Spline.Changed -= SplineChanged;
		private void SplineChanged(Spline spline, int arg2, SplineModification arg3)
		{
			if (splineContainer != null && spline == splineContainer.Spline)
				Init();
		}
#endif
	}
}
