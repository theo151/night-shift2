# NIGHT SHIFT  (v2.1)

A 3D pixel-art cyberpunk cab roguelike for iPhone, and a sister game to Void Stunts. It uses the same VS-02 car physics and deploy pipeline, but it is otherwise a new game.

**One night is one run.** A run covers five districts and then the Spire.
- **Driving a district:** each district is a shift with a quota to earn before curfew.
  - Stop beside waving fares, drive through parcel and stunt beacons, and deliver before the meter runs out.
  - Drifts, air, spins, near misses and smashes chain into style, which banks into cash and nitro.
  - Heat brings corp drones. Ram them while they dip low to zap.
- **Leaving a district:** when the quota is met the gate opens.
  - Pick 1 of 3 mods. There are 30 mods across six tags, and three of a tag gives a set bonus.
  - Moss patches you up at the pit. Then you choose which district comes next.
- **The finale:** the Warden gunship guards the Spire. Smash its 4 shield pylons, then ram its core 3 times before dawn.
- **Between runs:** a wreck ends the night, and Scrap and Rep come home with you. In Moss's garage you can:
  - buy permanent upgrades
  - unlock crew, who ride along with a perk
  - unlock two more cabs

## Controls (one thumb)
Put a thumb anywhere on the screen and point where you want to go.

| Action | How |
| --- | --- |
| Steer and accelerate | Point where you want to go |
| Brake | Hold your thumb still on the ring |
| Reverse | Point behind you |
| Hop | Tap |
| Nitro | Double-tap |
| Drift | Happens on its own in sharp turns at speed |

Keyboard: **WASD** to point, **SPACE** to hop, **SHIFT** for nitro.

## How it looks
The world is drawn by an orthographic camera at a fixed 3/4 angle.
- It renders into a render target about 200 art pixels on the screen's short side.
- That image is shown at an exact integer scale with point sampling.
- The camera snaps to whole texels and the leftover sub-texel offset slides the image, so motion is smooth with no shimmer.

The shaders (`Assets/Resources/Shaders`):
- **NSToon:** banded sun with tinted shadow, hard pixel shadows, quantised neon point lights that pool on wet ground, emission packed in vertex/atlas alpha, and a dithered cutaway that opens buildings between the camera and your cab.
- **NSXray:** shows the cab and drones through walls.
- **NSPixel (full-screen pass):** 1-px silhouette outlines, crease highlights, glow, banded fog and street mist, pixel rain, grade, and ordered-dither posterise.

Everything else is built at runtime:
- the atlas (facades, shopfronts, neon glyphs, billboards, graffiti, ground tiles)
- the districts, people, traffic, drones, garage, UI icons and portraits
- the music and sound effects

## Deploy (Windows)
Double-click `DEPLOY.bat`.
- It creates its own GitHub repo (default name `night-shift`), so Void Stunts is untouched.
- It stores your Unity login as secrets for the new repo, turns on Pages, and builds.
- The game appears at `https://<you>.github.io/night-shift/`.
- Because this is a new repository, it will ask for the Unity login once.

## Folders
| Folder | What it holds |
| --- | --- |
| `Assets/Scripts/Core` | Boot, mesh builder, sound synth |
| `Assets/Scripts/Render` | Pixel camera, moods and light pool, particles, atlas |
| `Assets/Scripts/World` | District generator, traffic and pedestrians, garage |
| `Assets/Scripts/Car` | VS-02 physics, the player cab and controls |
| `Assets/Scripts/Play` | Run flow, jobs, style, heat, drones, mods, Spire boss |
| `Assets/Scripts/Meta` | Save, upgrades, crew and dialogue |
| `Assets/Scripts/UI` | Pixel UI kit, HUD, screens |
| `Tools/preview` | Offline preview pipeline (C# harness, Blender render, numpy pixel pass) used to check the look without Unity |

Fonts are Silkscreen and Pixelify Sans, under the SIL Open Font License (see `Licenses/`).

## v2.0
- **Fixes**
  - The cutaway now only dissolves buildings, so nearby people, cars and props no longer vanish.
  - Text boxes are resized so text fits.
  - Steering: lane assist snaps your thumb's direction to the street, the car eases off the gas in tight turns, and walls make you slide instead of bounce. Only near head-on crashes cost hull.
  - Road ramps are now two-sided humps.
  - The image is crisper: no dither screen-door, no street mist, more contrast, higher resolution.
- **World**
  - Layered elevated expressways with ramps, neon underlighting and hanging vines. Drive on them, or hide from drones under them.
  - Dense jungle overgrowth: vine curtains on buildings and on cables over the streets.
  - Animated billboards and flickering neon.
  - A new wasteland district, THE DUST: mesas, empty highways, power pylons, a lonely gas station, a motel.
- **Characters**
  - Masked manga-style 40 px portraits.
  - The crew is rewritten with more voice.
  - New characters: the owl-masked Salesman, the corp AI HALCYON, and Juno.
- **Story:** the Dawn Protocol arc, told in scenes before every district, with an ending.
- **Mechanics**
  - Every fare has a trait: Gambler, Pacifist, Adrenaline Junkie, Wanted, Late for a Wedding, Motion Sick, Big Spender, Storyteller.
  - Salesman deals offer a boon with a price attached.

## v2.1
- **Visibility**
  - The overpasses are removed for now.
  - Roads are now 22 m wide, up from 14.
  - Three camera views (3/4, HIGH, TOP-DOWN) plus three camera angles. Change them in Settings, or switch views with the eye button in the HUD. HIGH is the default.
- **Crashes**
  - Only real side impacts count as crashes, measured by the actual change in speed. Ramps and kerbs never count.
  - Kerbs are now flush with the road.
- **Driving**
  - Point behind you and the cab swings round on the spot.
  - If you're stuck against something, the cab backs itself out.
  - Steering responds faster.
  - Every cab has +1 hull.
- **Air**
  - Tap is a bigger hop. Double-tap is a rocket jump plus nitro.
  - Keep your thumb down in the air to glide, and steer while flying.
  - Ramps throw you much higher.
- **Look**
  - Deeper blacks, punchier lights, no haze.
- **Blade Runner layer**
  - Searchlights sweeping up from the rooftops.
  - Flying spinner cars over the streets.
  - Steam rising from the road and rain splashes.
  - Giant animated ads on tall towers.
- **UI**
  - The UI renders smaller and finer.
  - The HUD is translucent.
  - Fewer pop-ups.
