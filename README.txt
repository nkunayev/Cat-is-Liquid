CS426 Assignment 6 - Cat is Liquid
Team: Tiffany Li, Yebeen Seo, Nurali Kunayev

Project Design and Rationale
For Hw06, we continued directly from our Hw05 prototype instead of rebuilding from scratch. Our core idea stayed the same: the player is a cat escaping a lab by switching between solid and liquid form.  
The goal for this assignment was to make the level feel more complete by layering AI behavior, Mecanim animation, and visual/physics polish on top of the existing gameplay loop.

We followed these design priorities:
- Keep the level readable so players can understand where to go.
- Combine puzzle spaces and movement spaces without making navigation confusing.
- Add pressure through timing/surveillance, but still leave recovery options.
- Keep all systems aligned with the escape/sneak theme.

How Everything Fits Together in Gameplay
- The player starts in a constrained lab area and progresses through puzzle and traversal spaces.
- Form shifting is still the central mechanic.
- Progression is gated by interactions (pins, quiz flow, timed gate behavior).
- AI systems increase tension and variety without changing the game’s core identity.
- Lights/materials/textures were used to make interactive zones easier to read in motion.

Physics / Lights / Textures
Per the assignment note, some required physics/lights/textures were already present in Hw05 and were refined in Hw06.

Physics constructs used:
- Rigidbody-based player movement/jump behavior.
- Collider-based interactions (Box/Capsule/Mesh colliders).
- Trigger-based gameplay events (pins, answer platforms, gate/camera related zones).

Lights used:
- 1 Directional Light for overall scene lighting.
- 1 red Point Light above the exit door (danger/focus cue).
- 3 yellow lights above the quiz screen area (interaction emphasis).

Textures/materials used:
- Multiple in-scene materials including ground, bridge, parkour, tunnel, quiz, and table surfaces.
- Texture-backed materials were used to visually separate gameplay zones.

AI Constructs (with ownership)
1) Security Camera FSM - Yebeen Seo
- State-based camera behavior (idle/sweep/alert/cooldown).
- Detects player in camera view and applies respawn pressure.

2) Adaptive Quiz Difficulty AI - Tiffany Li
- Quiz challenge adapts based on player performance.
- Difficulty trends easier/harder depending on how the player is doing.

3) Tunnel Gate FSM AI - Yebeen Seo
- Timed tunnel gate that cycles open/close.
- Adds timing-based navigation pressure without adding combat complexity.

4) Maze Guide Pathfinding AI - Yebeen Seo
- A guide cube uses NavMesh pathfinding to travel between the maze start and goal coordinates along a valid shortest route.
- Works as an in-level navigation hint so players can read the intended maze path while preserving movement/puzzle challenge.

Mecanim Constructs (with ownership)
1) Rigged Cat Character Animation - Yebeen Seo
- Integrated the rigged cat asset with Animator/Avatar controller setup.
- Used as the required rigged character Mecanim example.

2) Door Open Mecanim - Tiffany Li
- Door animation tied to progression conditions.

3) Update Door Mecanim - Tiffany Li
- Exit door: parameter-driven transition, locked in idle state until all 4 pin block are activated, and opening animation is played 
- cage door: opening sequence that uses state transition, its automatic and scriptless timer that open the door after a second

Contribution Clarity
- We split ownership by feature and listed contributor names per construct.
- We did not claim copied teammate AI as individual work.