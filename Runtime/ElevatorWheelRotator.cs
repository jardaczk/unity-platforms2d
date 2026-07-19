using System;
using UnityEngine;

namespace DemonDragon.Platforms2D
{
	/// <summary>
	/// Decorative helper: rotates wheel/gear transforms proportionally to the elevator's
	/// signed speed, so they spin with travel direction and stop when the elevator stops.
	/// </summary>
	public class ElevatorWheelRotator : MonoBehaviour
	{
		[SerializeField] Elevator elevator;
		[SerializeField] ElevatorWheel[] wheels;

		private void Update()
		{
			foreach (var wheel in wheels)
				wheel.transform.Rotate(0, 0, wheel.speed * elevator.SignedSpeedM * Time.deltaTime);
		}

		[Serializable]
		class ElevatorWheel
		{
			public Transform transform;
			public float speed;
		}
	}
}
