CS426 Spring 2026
Assignment 8
Project: Cat Is Liquid
Team: Tiff Li, Yebeen Seo, Nurali Kunayev

Beta Release Overview
For this beta release, we focused on making the game flow cleaner, the UI more consistent, and the ending sequence complete.  
Main improvements include:
- Opening screen with story and clear Start / Instruction / Quit options
- Instruction screen redesign for better readability and in-game guidance
- Escape flow connected to gameplay outcome (door unlock + outside trigger)
- Automatic transition into credits after successful escape
- Credits screen with auto-scrolling text and Replay / Quit options
- UI consistency pass across Start, Pause, and Credits screens


Feedback From Alpha Release and Response
Alpha feedback indicated that:
- The beginning and ending flow were unclear
- UI looked inconsistent between screens
- Instructions were not surfaced cleanly to the player

Response implemented in beta:
- Added structured opening flow with readable story context
- Added dedicated instruction screen from opening menu
- Added complete end-state sequence (escape message -> credits)
- Standardized button typography, spacing, and layout behavior across menu states
- Improved readability and visual consistency of key menu elements
- update camera position and movement
- overall map changes like adding rooms and vent openings

Shader Design
- Tiff: Added interactive changes to quiz answer platform
- Yebeen: Added a shader of a pathfinder with emissive purple style so players can quickly distinguish the guide object from environment assets.
- Nurali: Added glow highlight polish for interactables so important objects stand out more clearly during gameplay; For better look, change the lighting of the whole map to fit theme


Writing Contributions
1) Opening writing
- Added concise opening story text introducing the cat, lab setting, and core transformation mechanic.

2) Credits writing
- Added structured credits presentation with:
  - Course context
  - Team listing
  - Asset and sound attribution section

3) Tutorial Banner on game screen
- Added interactable tutorial to improve game experience
  - Controls
  - Game Rules


Contributions
[Yebeen Seo]
- Implemented and refined the opening screen flow
  - Added short, but concise story presentation
  - Added and tuned Start / Instruction / Quit buttons and layout
- Implemented credits pipeline and end-state UX
  - Connected escape condition to ending flow
  - Added “Cat is Escaped!” transition timing
  - Added automatic credits playback with Replay / Quit behavior
- Implemented and adjusted outside-ground escape trigger handling
  - Added fallback behavior to reduce scene dependency issues
- Performed UI consistency polish across Start / Pause / Credits
  - Aligned typography weight and size
  - Fixed button spacing and centering
  - Improved overall layout consistency
- Updated instruction screen readability and presentation
- Replaced deprecated tutorial-related API calls for better Unity compatibility
- Implemented a custom shader/material for the pathfinding guide object
  - Used an emissive purple style to improve gameplay readability and guide visibility

[Nurali Kunayev]
Implemented environment lighting polish and interactable glow shader work:
  - Improved overall scene lighting to better support the sci-fi lab atmosphere
  - Added glow polish for interactable objects such as pins to improve gameplay readability
- Improved player control and movement behavior:
  - Improved mouse look / mouse control behavior
  - Fixed jump logic issue that allowed an infinite amount of jumps
- Expanded gameplay and onboarding:
  - Added another room challenge
  - Added an interactable tutorial to better introduce gameplay interactions

[Tiffany Li]
Implemented shaders to answer platforms
  - change colors for right or wrong with the screen
Improve map design
  - use assets to make the rooms more on theme of a lab
  - adding and fixing box collider on all things
Fix camera placement
  - to avoid getting blocked by walls in the maze

Asset / Sound Credits Used (Unity Asset Store)
- 3D Laboratory Environment with Apparatus
- Small Kit 3D Stylized Petshop Asset (Bublisher)
- Free_cat (Ladymito)
- Keys (Gabies_Assets)
- Low-Fi Sci-Fi Starter Pack (ULTRA FORGE STUDIO)
- HALFTONE SFX PACK LITE (VOiD1 Gaming)
- WaterVFX
- FreeLabAssets


Design Rationale
Our beta changes were made to make the player experience more coherent from start to finish:
- Better onboarding at game start
- Clearer instruction access
- A proper gameplay-to-ending payoff loop
- Cleaner and more unified UI language across major screens
- Improved mouse/control behavior for smoother play
- Fixed infinite jump issue
- Added another room challenge to expand gameplay
- Added an interactable tutorial to improve onboarding and clarity
