# Art Direction · Reviewing a Real Game Screen

Translate the emotion, visual promise, and player decision from [QUALITY.md](QUALITY.md) into a single frame, then into motion. Unless the user provides references, establish your own direction before browsing past projects.

## Visual vocabulary

- **Camera & silhouette:** What must the player read first? Allocate space for the main object, interaction zone, and breathing room around that answer. If multiple focal points exist, design how the eye moves between them.
- **Value & color:** Which single piece of information deserves the strongest light-dark contrast? If you desaturate the frame to grayscale, do critical distinctions still survive via shape, scale, position, or motion?
- **Surface, depth & typography:** Decide where detail concentrates. Do edge language, bevel/line weight, light direction, material depth, scale, and typography belong to the same world? If a visual mismatch is intentional, state what emotion it creates.
- **Time & tactile response:** Review input, anticipation, contact, and settle at real speed. Camera, audio, and effects should reinforce the same physical event. A still screenshot alone never validates a kinetic game.

## Five craft layers beyond a clean prototype

Use these as diagnostic questions. Choose techniques that serve the visual promise, interaction, and performance budget.

1. **Staging & visual hierarchy:** Compose a deliberate world or visual field around the action. Protect interaction and UI readability through contrast, framing, and negative space, including during peak activity.
2. **Visual differentiation:** Make gameplay roles distinguishable through silhouette, value, texture, material response, or motion. Check critical distinctions in grayscale and at gameplay speed.
3. **Form & functional detail:** Give defining shapes intentional proportions, edges, and authored detail. Let visual cues communicate possible actions, direction, and constraints at target screen size.
4. **Spatial coherence & contact:** Make relationships between elements convincing through overlap, alignment, contact, deformation, shadows, or coordinated motion. Check that these relationships survive interaction.
5. **Unified presentation & consequence:** Coordinate typography, interface, art, and motion within one visual language. Let meaningful actions produce visible consequences in the object, scene, or surrounding presentation.

When repeated content exposes a common pattern, reuse its production method and parameterize meaningful variation while preserving each example's visual identity.

## Production method & placeholder honesty

- **Intentional minimalism vs. programmer placeholder:** Minimalist 2D/Canvas art can be iconic when crafted deliberately with strong proportions, lighting, and motion. What fails is defaulting to the easiest-to-code circles/rectangles and accepting them as final art.
- **Match method to visual promise:** Before coding visuals, explicitly choose between licensed ready-made asset packs, custom illustrations/sprites, 3D meshes, custom shaders, or procedural rendering. Record why the chosen method can actually hit your visual target.
- **Compare against an independent reference, not just your old build:** Relative improvement over an earlier ugly prototype is not absolute quality. Place a real running screenshot at target device size next to a strong shipped reference (or concept target) and state the remaining quality gap honestly.

## Diagnose before decorating

Compare the live moment at target size with an independent visual reference. Extract its 2–3 strongest perceptual qualities, name the largest visible discrepancies, and state explicitly what should deliberately differ for gameplay.

Inspect in descending order of visual impact:
1. **Whole frame** — composition, subject scale, negative space, focal hierarchy, and contrast.
2. **Defining forms** — silhouette, construction, surfaces, typography, and distinctive authored detail.
3. **Interaction over time** — anticipation, input intent vs. visual presentation, contact, consequence, recovery, and return of control.

Choose the highest-impact discrepancy. If the current production technique hits a ceiling, change technique rather than polishing around it. Allocate fidelity where players actually look and interact, and remove competing elements before adding decoration.

## Decision-driving comparison

Compare two real gameplay frames on the same device, camera, state, and scale. Ask:
- Which option guides the eye to the right cue at the right instant?
- Which option makes a fresh viewer want to **touch** the object on screen?
- If you temporarily remove a decorative element and readability, mood, and feel do not suffer, cut its cost.
- Never inspect only the calmest frame — inspect the busiest or fastest moment too.

Keep concept art strictly separate from real gameplay proof. Verify asset usage and redistribution licenses separately. In delivery, show before/after frames (or concept vs. live frame), a short motion capture when relevant, the top resolved defect, any remaining placeholder gap, and open risks. Validate visual appeal with open-ended human reactions in [PLAYTEST_LOG.md](../templates/PLAYTEST_LOG.md) without showing the older build first.
