# Changelog

## [1.0.0] - 2026-07-19

### Added
- Initial release, extracted and refactored from the BelialTest project.
- `Elevator` spline-driven moving platform: stop points with wait times, speed ramping via `AnimationCurve`, `None`/`PingPong`/`Loop` modes, exact stop alignment, `Idle`/`Moving`/`Waiting` state machine.
- Public travel API: `MoveToStopPoint`, `MoveToKnot`, `MoveToNormalized`, `MoveToStartAndStop`, `MoveToEndAndStop`, `Stop`, `Resume`.
- UnityEvents: `OnStopPointReached`, `OnDeparted`, `OnEndReached`.
- Paternoster support: multiple `ElevatorPlatform` cabins with normalized offsets, wrap-around teleport handling in `Loop` mode; automatic migration from the older single-platform serialized data.
- `ElevatorWheelRotator` decorative rotation helper driven by `SignedSpeedM`.
- `SplineToSpriteShapeConvertor` spline-to-SpriteShape path visualization with auto-update and stale point cleanup.
- `FloatingPlatform` (anchor bobbing), `FallingPlatform` (shake, drop, respawn, events), `ConveyorBelt2D` (surface acceleration along local +X) and `SwingPlatform` (deterministic pendulum arc with edit-mode preview).
- `GameObject > 2D Object` generators for Elevator, Floating Platform, Falling Platform, Conveyor Belt and Swing Platform, building working objects from built-in primitives; the elevator includes SpriteShape path visualization with a bundled default profile.
- Custom inspector: edit-mode preview slider, Edit Spline Path tool toggle, Generate PathVisualization, Add Platform / Distribute Evenly, inline offset sliders in the Platforms list, scene-view stop point handles and validation warnings.
