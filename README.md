# Demondragon Platforms2D

2D moving platform system for Unity built on the Splines package.

## Features

- **Elevator** — spline-driven moving platform with:
  - stop points on spline knots (clickable sphere handles in the Scene view) with per-stop wait times
  - speed ramping near stops via `AnimationCurve` (min/max speed, smooth distance)
  - looping modes: `None` (one-way), `PingPong`, `Loop`
  - exact stop alignment (no overshoot past a stop point)
  - `MoveToStopPoint` / `MoveToKnot` / `MoveToNormalized` / `Stop` / `Resume` API for call buttons and levers
  - `OnStopPointReached`, `OnDeparted`, `OnEndReached` UnityEvents — wire up doors, sounds and switches without code
  - state machine (`Idle` / `Moving` / `Waiting`) and `SpeedM` / `SignedSpeedM` for VFX
- **Paternoster mode** — multiple `ElevatorPlatform` cabins on one path with fixed offsets that wrap around in `Loop` mode; offsets editable inline in the Platforms list with live scene preview.
- **FloatingPlatform** — hovering platform bobbing around its anchor (per-axis amplitude, period, phase shift).
- **FallingPlatform** — crumbles when something lands on top: shakes, drops under gravity and optionally respawns; `Crumble()`/`Respawn()` API and `OnShakeStarted`/`OnFell`/`OnRespawned` events.
- **ConveyorBelt2D** — accelerates dynamic rigidbodies resting on the surface along its local +X (rotate for slopes, negative speed to reverse).
- **SwingPlatform** — deterministic pendulum arc around a pivot with optional platform tilt; edit-mode preview and arc gizmo.
- **ElevatorWheelRotator** — decorative gear/wheel rotation driven by elevator speed and direction.
- **SplineToSpriteShapeConvertor** — mirrors a spline into a SpriteShape for path visualization (rails, chains) with optional live auto-update.
- **GameObject > 2D Object menu** — generators for Elevator, Floating Platform, Falling Platform, Conveyor Belt and Swing Platform build ready-to-run objects from built-in primitives. Restyle them with your own sprites and save as prefabs.
- Custom inspector with edit-mode preview slider, spline edit toggle, platform management buttons and validation warnings.

## Installation

Add via Package Manager (Add package from git URL):

```
https://github.com/jardaczk/unity-platforms2d.git
```

or pin a version:

```
https://github.com/jardaczk/unity-platforms2d.git#v1.0.0
```

## Quick start

1. `GameObject > 2D Object > Elevator`.
2. Edit the path with the **Edit Spline Path** button; toggle stop points by clicking the sphere handles on knots.
3. Pick a looping mode. For a paternoster: set `Loop`, remove stop points and click **Add Platform** a few times.
4. Replace the placeholder sprites and SpriteShape profile with your own art and save as a prefab.

## Requirements

- Unity 6000.0+
- com.unity.splines, com.unity.2d.spriteshape, com.unity.mathematics
