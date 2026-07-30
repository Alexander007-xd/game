# Dreaming Fields 🌸

A mobile-optimized anime-style semi-open world exploration game built with Unity.
Explore rolling hills, flowing rivers, and magical forests in a peaceful dreamlike environment.

> **Genre:** Adventure / Exploration / Light RPG  
> **Platform:** Android / iOS (mobile-first)  
> **Engine:** Unity 2022.3 LTS (URP)  
> **Target:** 30-60 FPS on mid-range mobile devices  

---

## ✨ Features

### World
- **Semi-open world** — freely explore a bounded but spacious anime environment
- **Day/Night cycle** — smooth transitions with dynamic sky colors, stars, and lighting
- **Procedural terrain** — rolling hills with Perlin noise, soft grass, and ambient fog
- **Flowing water** — animated rivers/lakes with reflections and wave displacement
- **Wind system** — Perlin-based wind affecting grass and trees
- **Ambient particles** — fireflies at night, glowing dust, floating sparkles

### Player
- **Stylized anime character** — with smooth movement and animation system
- **Joystick controls** — mobile-optimized virtual joystick with acceleration/deceleration
- **Smooth camera** — third-person follow with collision avoidance, cinematic tilt, and move shake
- **Interaction system** — tap objects for feedback and effects
- **Collectibles** — floating glowing items scattered across the world

### Visual Style
- **Toon shading** — custom ramp lighting with rim highlights and outlines
- **Soft palette** — pastel anime colors with gentle bloom-like glow
- **Mobile-optimized** — dynamic resolution, LOD system, and quality auto-detection

### Audio
- **Lo-fi / anime BGM** — calm background music with crossfade
- **Ambient layers** — wind, water, night insects
- **SFX system** — footstep sync, interaction sounds, collectible chimes

---

## 📁 Project Structure

```
Assets/
├── Art/
│   ├── Models/          # 3D models (character, environment)
│   ├── Textures/        # Texture atlases and materials
│   └── Animations/      # Animation clips and controllers
├── Scripts/
│   ├── Player/          # PlayerController, PlayerAnimator, PlayerInteraction
│   ├── Camera/          # ThirdPersonCamera
│   ├── UI/              # UIController, VirtualJoystick, ActionButton
│   ├── World/           # DayNightCycle, WindController, WaterController, etc.
│   ├── Interaction/     # InteractableObject, Collectible
│   ├── Audio/           # AudioManager
│   ├── Optimization/    # PerformanceManager, LODGroupSetup
│   ├── Managers/        # GameManager (central orchestrator)
│   └── Editor/          # WorldBuilderEditor tool
├── Shaders/             # AnimeToon, SoftGrass, WaterReflection, GlowEffect
├── Prefabs/             # Player, environment, UI, interactables
├── Materials/           # Material instances
├── Resources/           # Runtime-loaded assets
├── Scenes/              # Game scenes
└── Fonts/               # UI fonts
ProjectSettings/         # Unity project configuration
Packages/                # Package manifest
```

---

## 🚀 Getting Started

### Prerequisites
- **Unity 2022.3.20f1** (LTS) or later
- **Universal Render Pipeline (URP)** 14.x

### Setup Instructions

1. **Clone or download** this project to your machine

2. **Open in Unity:**
   - Launch Unity Hub
   - Click "Add project from disk"
   - Select the `F:/game/` folder
   - Open the project (Unity will import and compile)

3. **Initial import:** Unity may take a few minutes to import all assets and compile shaders on first open. Wait for the spinning icon in the bottom-right to stop.

4. **Open the main scene:**
   - Navigate to `Assets/Scenes/`
   - Open `MainScene.unity` (or create a new scene and add the GameManager prefab)

5. **Set up the scene:**
   - Create a new scene (File → New Scene)
   - Add required systems:
     ```
     Hierarchy:
     ├── GameManager (add GameManager.cs component)
     ├── WorldGenerator (add WorldGenerator.cs) → Click "Generate World"
     ├── Camera → ThirdPersonCamera (add ThirdPersonCamera.cs)
     ├── UI → Canvas with UIController, VirtualJoystick, ActionButtons
     ├── AudioManager (add AudioManager.cs)
     └── DayNightCycle (add DayNightCycle.cs) → set sky material
     ```
   - Or use the **WorldBuilder** editor tool (select WorldGenerator → Custom Inspector)

6. **Create player character:**
   - Import/create a 3D anime character model (FBX/glTF)
   - Add PlayerController, PlayerAnimator, PlayerInteraction components
   - Tag as "Player"
   - Assign the character in GameManager's player prefab slot

7. **Test play:**
   - Press Play in the Unity Editor
   - Use WASD/arrow keys on desktop or the virtual joystick on mobile
   - Camera follows automatically — right-click drag to orbit (desktop)

### Mobile Build
1. **Switch platform:**
   - File → Build Settings → Switch Platform (Android/iOS)
2. **Build settings:**
   - Android: Set minimum API level 26+, enable ARM64
   - iOS: Set target iOS 13+, enable Metal
3. **Build and run:**
   - Connect device via USB
   - Build & Run

---

## 🎮 Controls

### Desktop (Editor testing)
| Action | Control |
|--------|---------|
| Move | WASD or Arrow Keys |
| Look around | Right-click + drag |
| Sprint | Left Shift |
| Jump | Space |
| Interact | E |
| Zoom | Mouse scroll wheel |
| Pause | Escape |

### Mobile
| Action | Control |
|--------|---------|
| Move | Left virtual joystick |
| Look around | Swipe on screen (right side) |
| Sprint | Hold run button |
| Jump | Tap jump button |
| Interact | Tap interact button |
| Zoom | Pinch gesture |
| Pause | Back button |

---

## 🧠 Script Architecture

### Core Systems

| System | Script | Description |
|--------|--------|-------------|
| Player | `PlayerController.cs` | Movement, physics, footstep audio |
| Player | `PlayerAnimator.cs` | Animation state management |
| Player | `PlayerInteraction.cs` | Detects and triggers interactables |
| Camera | `ThirdPersonCamera.cs` | Follow, damping, collision, shake, tilt |
| UI | `VirtualJoystick.cs` | Mobile joystick with dead zone and response curve |
| UI | `ActionButton.cs` | Press/release with cooldown and visual feedback |
| UI | `UIController.cs` | HUD, notifications, collectible display |
| World | `DayNightCycle.cs` | Time, sky colors, celestial bodies |
| World | `WindController.cs` | Perlin wind, gust system, shader parameters |
| World | `WaterController.cs` | Animated waves, reflection, flow |
| World | `ParticleManager.cs` | Fireflies, dust, sparkles (day/night-aware) |
| World | `WorldGenerator.cs` | Procedural terrain, vegetation, props |
| Interaction | `InteractableObject.cs` | Base interaction class with events |
| Interaction | `Collectible.cs` | Floating collectible with bobbing and glow |
| Audio | `AudioManager.cs` | Music crossfade, ambient layers, SFX pool |
| Optimization | `PerformanceManager.cs` | Dynamic resolution, quality auto-detect |
| Optimization | `LODGroupSetup.cs` | Automatic LOD group generation |
| Core | `GameManager.cs` | System initialization and coordination |

### Event Flow

```
Touch Input → VirtualJoystick → PlayerController.MoveInput
                                   ↓
                            PlayerController.Update()
                                   ↓
                         CharacterController.Move()
                                   ↓
                            ThirdPersonCamera.LateUpdate()
                                   ↓
                           Camera follows with damping

Interaction: Tap → PlayerInteraction → InteractableObject.Interact()
                                                    ↓
                                             UnityEvent + Callback
```

---

## 🎨 Custom Shaders

| Shader | Purpose |
|--------|---------|
| `AnimeToon.shader` | Main character shading with ramp lighting, rim, specular, outline |
| `SoftGrass.shader` | Grass with wind displacement, player interaction push, alpha cutout |
| `WaterReflection.shader` | Animated water with depth coloring, screen-space reflection, foam |
| `GlowEffect.shader` | Billboarded glow sprites with pulse animation, additive blend |

### Shader Parameters
- Global wind parameters sent by `WindController`:
  - `_WindDirection` (Vector4)
  - `_WindStrength_Global` (Float)
  - `_WindSpeed_Global` (Float)

---

## ⚡ Performance Optimization

### Built-in Systems
- **Dynamic Resolution**: Automatically scales render resolution to maintain target FPS
- **LOD Groups**: Multi-level detail for environment objects
- **Quality Auto-Detect**: Detects device capability and applies appropriate settings
- **Efficient Particles**: LOD-based particle emission rates
- **Shadow Limits**: Real-time shadows limited to main directional light
- **Texture Budget**: Texture quality reduction on low-end devices

### Performance Targets
| Device Tier | Target | Resolution Scale | Shadows |
|-------------|--------|-----------------|---------|
| High-end | 60 FPS | 1.0x | Full |
| Mid-range | 30-45 FPS | 0.8x | Low |
| Low-end | 30 FPS | 0.6x | Disabled |

### Optimization Tips
- Reduce `terrainResolution` in WorldGenerator (default 64, try 32 for low-end)
- Decrease `treeCount` and `particleCount`
- Set `shadowDistance` lower in PerformanceManager
- Use texture atlases and limit texture sizes to 512x512 or lower

---

## 🔧 Configuration

### GameManager Settings
Located on the GameManager GameObject in your scene:

| Setting | Description | Default |
|---------|-------------|---------|
| `startTimeOfDay` | 0=midnight, 0.25=dawn, 0.5=noon, 0.75=dusk | 0.25 (dawn) |
| `progressTimeAutomatically` | Auto-advance time | true |
| `autoSpawnPlayer` | Spawn player on start | true |

### WorldGenerator Settings
| Setting | Description | Default |
|---------|-------------|---------|
| `worldSize` | Total world dimensions (X, Z) | 200x200 |
| `hillHeight` | Max terrain height | 8 |
| `hillFrequency` | Terrain noise frequency | 0.02 |
| `terrainResolution` | Vertices per axis | 64 |
| `treeCount` | Number of trees to spawn | 80 |

---

## 🎬 Creating Content

### Adding New Interactables
1. Create a GameObject with a Collider
2. Add `InteractableObject` component
3. Set layer to "Interactable"
4. Configure prompts and events in inspector
5. Optionally add child visual indicators

### Adding Collectibles
1. Create a GameObject with SphereCollider (trigger)
2. Add `Collectible` component
3. Set layer to "Collectible"
4. Configure float speed, rotation, value
5. Assign collect effect particle system and sound

### Custom Animations
1. Create animations in your DCC tool (Blender, Maya)
2. Export as FBX with animation
3. Set up an Animator Controller with blend tree
4. Assign to PlayerAnimator's Animator reference
5. Update animation parameter names in `PlayerAnimator.cs`

---

## 🧪 Testing

### Unity Editor
- Press Play — uses keyboard/mouse for input
- The virtual joystick still works in editor if you have a touch-enabled display
- Use Scene view to inspect world generation
- WorldBuilder editor tool provides quick actions

### Remaining Implementation Notes

Some aspects require custom assets to be created or imported:

**3D Models Needed:**
- Anime character model (FBX with rig)
- Low-poly trees (3-5 variants)
- Rocks and flowers
- Grass blades (billboard or mesh)

**Animations Needed:**
- Idle breathing
- Walk cycle
- Run cycle
- Jump/land
- Interaction gesture

**Audio Files Needed:**
- Lo-fi BGM tracks (place in Resources/Audio/)
- Footstep sounds (SFX group "footsteps")
- Ambient wind loop
- Water flow loop
- Collectible chime

Place these in the appropriate `Resources/Audio/` folders and reference them in `AudioManager`'s inspector arrays.

---

## 📄 License

MIT License — see LICENSE file for details.

---

## 🙏 Credits

Built with Unity 2022.3 LTS & Universal Render Pipeline
Custom shaders written in ShaderLab / HLSL
Toon shading inspired by cel-shading techniques for mobile

---

*"Where dreams touch the earth and stars dance on water..."*
