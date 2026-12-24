# Game Quality · Start With One Scene

Any agent can use this guide in a clean session with no prior chat history. Genre, target device, art direction, scope, and budget come from the active project. Preserve the user's chosen direction; if a decision is missing, state one small, reversible assumption. In the concept phase, plan the items below; if a working build exists, play and inspect it first.

## 1. Choose the direction

Complete this sentence with verbs specific to this game:

> When the player notices ___, they choose to ___. As a result, ___ changes. On the next attempt, I want them to wonder ___.

Produce your own answer first. Unless the user gave a specific reference, brainstorm two genuinely distinct directions for the same 10–30 second moment without looking at past games. In one, change the information the player perceives; in the other, change the risk, timing, or form of expression. If two ideas only differ in color palette or names, rethink them. Do not build two full prototypes.

Pick one. Tie the reason to observable player behavior, and write one sentence stating what observation would falsify your choice. If improving an existing game, also state which working behavior you will preserve.

**Anti-generic filter:** What moment could a player describe to a friend tomorrow in their own words? If you strip all proper nouns, does your direction still fit dozens of existing games? If so, sharpen a rule, cost, perspective, or physical consequence. Design a clear gap between what the player first expects and what happens — and make the reason click immediately afterward. For short-session tactile or cozy games, distinctiveness can live in the physical sensation and visual transformation of one simple action — never add cerebral friction that kills effortless flow.

## 2. Visual quality gate (appeal, not just clarity)

Clean readability prevents amateur clutter, but it does **not** guarantee a game people want to touch and play. Before scaling content, every first playable slice must pass five visual checks:

1. **Define the visual promise.** What specific object or world on screen makes a player want to reach out and touch it — and why? Do not let raw numbers or abstract diagrams become the primary face of the game unless the genre explicitly demands it.
2. **Choose the production technique deliberately.** Weigh licensed ready-made assets, custom illustrations/sprites, 3D models, custom shaders, and procedural generation. Never default to the easiest-to-code placeholder shapes as final art. Minimalist 2D/Canvas can be extraordinary when intentional, but programmer geometry must never be passed off as finished craft.
3. **Set an independent quality reference.** Benchmark shape, surface, lighting, and motion against strong shipped examples with a similar goal — not merely against your own uglier earlier build (*relative improvement is not absolute quality*).
4. **Build one scene in real gameplay and report the gap honestly.** Compare your visual target against the real running frame at target screen size. If placeholder geometry or missing shading remains, label it explicitly as **placeholder** — not as finished art.
5. **Validate standalone with fresh eyes before scaling.** Show the slice without showing an older version. Watch what players find appealing, what they instinctively touch, and what detail they remember. Do not scale to 10–30 levels until 1–2 objects hold up on their own.

**Core craft lenses (see [ART_DIRECTION.md](ART_DIRECTION.md)):**
- **Focus:** What reads first? Where does the eye move during action? What stays legible afterward? Pull back competing elements.
- **Form:** Choose shapes, surfaces, silhouettes, and motion that explain function. What detail still belongs unmistakably to this game if you hide the title and logo?
- **Craft:** Check silhouettes, type hierarchy, alignment, edges, and overlaps at the smallest target screen size. Fix visible flaws before adding decorative effects.
- **Feel:** Align anticipation, contact, response, audio, and settle time with the chosen emotion. Cut decorative delays that block player input. Never rely on color or sound alone for critical state.

Use the five craft layers in [ART_DIRECTION.md](ART_DIRECTION.md) to diagnose the gap between a working prototype and the visual promise. Report task completion, G2 visual acceptance, and eligibility to scale content separately.

## 3. Make the decision playable

1. Pick one normal input, one boundary/invalid input, and one recovery path. For each, verify *"what the player expects → what the engine actually does → how the player sees it."* Indicators must match real engine state.
2. **Reveal hidden laws on first interaction.** If the game relies on an invisible rule (multiplication, chain transfer, cooldown, state link), do not write a text tutorial — visually animate or highlight that causality on the object itself during the first relevant move, then check whether the player predicts the next situation unaided.
3. **Design first success, then break the habit.** After the first clear win, repeat the simplest strategy on a second situation and show why it falls short. The difference can be choice, timing, mastery, or expression. If a game is open-ended exploration, do not invent forced fail states.
4. **Question the second situation's value.** If no new relationship is discovered and no skill deepens, revise the core rule before adding more content.
5. Check interruption/recovery if relevant. Menus, progression, and rewards stay out of scope unless explicitly requested.

### Test the same decision twice

Before spending on generated assets for an interaction, prove the decision with existing assets or a local stand-in. Keep the working version for comparison. A stand-in can establish control while visual acceptance stays open. If art itself is the uncertainty, isolate that test. For any paid generation, get explicit approval and count pending jobs against the cap. On timeout, check the original request and its charges before any retry. Leave unresolved costs pending.

- **Run A.** From a known state, use normal controls to reach the intended outcome. Predict the visible cue and engine state before playing.
- **Run B.** Restore the same start (fix the seed where possible). Change one input, try a late release or simply do nothing. Predict what should differ and what must stay unchanged. Check both the screen and the state. Recover or reset, check what persisted, then repeat A.
- **Example.** Release a dragged tile over a socket, then just outside it. Only the first release should fill the socket. After a miss, the tile should still be draggable and a valid drop should work once.

If both runs trigger the same sequence where the choice should matter, trace input and state before polishing. This checks control within one situation. Still test how the player adapts in the second situation.

## 4. Verify, polish within budget, and stop

**G1 establishes that the moment works. G2 establishes that the same moment deserves to be played.** When G2 or visual elevation is requested, reserve a separate craft budget before implementation. At the first working baseline, capture the playable moment, record the behavior that must survive, and freeze **feature scope** (no extra levels, menus, or meta systems). Reassess the result as an art director and player before continuing: a functioning implementation is provisional, and replacing its presentation or interaction technique remains in scope when justified by evidence.

Spend **2–3 budgeted polish passes** on the same scene. In each pass, identify the largest remaining perceptual or feel gap, predict the visible improvement before editing, fix that weakness and closely related flaws, then re-verify under matched conditions.

From the first working build onward, collect four engine-agnostic pieces of evidence:
1. **Reproducible start** (exact command, seed/level, and build/commit).
2. **Real player input** (actual pointer/touch/keyboard flow, including invalid input and recovery/undo).
3. **Readable game state** (confirm visual state matches engine state).
4. **Target-size screenshots / motion capture** (if you cannot capture or inspect real screenshots, leave visual acceptance explicitly **unverified**).

| Check | Required evidence | First intervention if weak |
|---|---|---|
| First glance | Real player-camera frame at target size. If HUD is hidden, does the goal and visual appeal hold up? | Framing, focal hierarchy, and surface/lighting craft. |
| Cause & effect | Before/after of real input, engine state record, invalid-input feedback, and recovery | Align visual indicator with engine truth; move feedback to the point of action. |
| Motion & feel | Short capture at target speed. When does control return? | Trim input lag, camera noise, and overlapping reactions. |
| Distinctiveness & appeal | Live frame compared against an independent quality reference | Upgrade production method or silhouette/material craft; cut generic filler. |
| Human playtest | Unaided first move, hesitation, remembered detail, and voluntary continuation | Fix the single highest-frequency friction point and re-test fresh players. |

Label each delivered shot by origin (live input, scripted replay, offline render, generated video, or concept art). Keep the build and replay steps with gameplay captures. A scripted run can reproduce a defect but cannot establish human play. Open the final exported clip, check motion and listen for expected audio. Mark any unchecked channel **unverified**.

In delivery, tie the strongest moment, weakest moment, polish passes taken, any placeholder gap, and open risks directly to evidence. Label anything unrun or unseen as **unverified**. A pretty screenshot does not prove good gameplay, and green automated tests do not prove fun. Stop when the time or polish budget ends.
