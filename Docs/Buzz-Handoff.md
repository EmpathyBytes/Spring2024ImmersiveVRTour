# Buzz, the AI tour guide: handoff guide

Buzz is an animated Georgia Tech yellow-jacket guide inside the VR campus tour. Visitors summon him in any room, ask questions from a menu, by typing, or by speaking, and he answers in a speech bubble.

**Demo video:** https://www.youtube.com/watch?v=R4r2SMI9Fjg (unlisted) shows Buzz answering, speaking, avoiding the laser pointers, and using voice input on a Quest 3.

## Accounts you will need to create
Buzz's live answers and voice depend on two outside services. Nothing in this repo contains anyone's keys, so the next team must make its own accounts:

1. **Anthropic (Claude API)** at console.anthropic.com. Create an account, add billing, and create an API key. Buzz uses the Claude Messages API with a small, fast model (`claude-haiku-5-5`, set as `FastModel` in `BuzzGuide.cs`) and no web search, so answers come back in a couple of seconds. It answers from `Assets/Resources/Buzz` knowledge text, so add facts there to teach him more.
2. **Cloudflare** at cloudflare.com. A free account is enough. It hosts the relay (a Worker) and runs two Workers AI models: speech-to-text (Whisper) and Buzz's spoken voice (Deepgram Aura-2, speaker `apollo`, set in `Tools/buzz-relay/src/index.js`). Cloudflare retires models from time to time (MeloTTS already was), so if the voice goes silent check the model catalog first.

Without these, Buzz still works but only gives preset offline answers, and the **Speak** button says voice needs the relay.

Do not reuse the previous team's keys or relay. Create new ones and set a spending limit on the Anthropic key.

## Setting up the relay (about 5 minutes)
The headset cannot safely hold an API key, so the app talks to a small relay that holds it.
```
cd Tools/buzz-relay
npx wrangler login
npx wrangler secret put ANTHROPIC_API_KEY     # your Anthropic key
npx wrangler secret put BUZZ_TOKEN            # a long random string you invent
npx wrangler deploy                           # prints https://buzz-relay.<you>.workers.dev
```
Then create `Assets/Resources/Buzz/BuzzRelay.txt` with two lines: the Worker URL, then the same `BUZZ_TOKEN`. This file is git-ignored on purpose; never commit it. Rebuild the app after creating it.

For testing in the Unity Editor only, you can instead set an `ANTHROPIC_API_KEY` environment variable.

## Controls
- **Ask Buzz** button: top right of the view in every room. Open it by poking it with a hand, aiming a controller laser and squeezing the trigger, or pressing **B** (right controller). **B** also closes Buzz.
- **Left thumbstick:** makes Buzz, his menu and his speech bubble bigger or smaller together.
- **Menu:** four preset questions, **Type your own question** (on-screen keyboard, laser and trigger only), **Speak your question** (mic), **Repeat**, **Say goodbye**.
- While Buzz is open, the tour's own map markers and exit spheres are switched off so presses only reach him. They return when he is dismissed.

## Where things are (`Assets/Scripts/Buzz/`)
| File | What it does |
|---|---|
| `BuzzTourBootstrap.cs` | Creates the Buzz controller automatically in the six tour scenes |
| `BuzzTourController.cs` | Ask Buzz button, menu, keyboard, layout and zoom, B button, Speak button |
| `BuzzGuide.cs` | Calls Claude (directly or through the relay), offline answers, speech bubble |
| `BuzzRelay.cs` | Reads the relay URL and token from `BuzzRelay.txt` |
| `BuzzVoice.cs` | Records the mic, sends it to the relay for transcription |
| `BuzzSpeech.cs` | Speaks every reply: asks the relay's `/speak`, plays the audio sentence by sentence, and shows the bubble as the voice starts. `Pace` (1.1) sets the speaking speed |
| `BuzzTouchers.cs` | Controller lasers and hand/finger touch points; switches off tour buttons while Buzz is open |
| `BuzzPokeButton.cs` | The world-space buttons (poke, laser, mouse in the Editor) |
| `BuzzMotion.cs`, `BuzzCharacterAnimator.cs`, `BuzzMascotLoader.cs`, `BuzzBee.cs`, `BuzzSummon.cs` | Buzz's model (built at runtime from `Resources/Buzz/Buzz_Mascot_obj.txt`), walking and animation |
| `Resources/Buzz/BuzzKnowledge.txt` | Facts given to Claude; add new info here |
| `Tools/buzz-relay/` | The Cloudflare Worker |

## Statues (Einstein)
The Einstein statue scene is reachable from the Main Menu map (the "Einstein Statue" cube near the middle of the campus map; `OnboardingEinstein` is in the build list) and has an exit button back to the menu. To make or change a statue:
1. Generate a 3D model from photos with an image-to-3D tool (the free TRELLIS Hugging Face Space worked; export a `.glb`). Free GPU quota runs out, so retry later if it says you reached the limit.
2. `Tools/statues/glb_to_obj.py in.glb out_folder Name` converts it to an OBJ plus texture Unity can import.
3. Recolour it as bronze: `python3 Tools/statues/make_bronze_textures.py Name_basecolor.png <folder>` turns the generator's blotchy colours into dark bronze and derives a normal map, keeping its fine detail (face, clothing folds). Then `Tools/statues/bronze_statue.py` (needs `pip install bpy`) merges duplicate vertices so shading is smooth and previews the result. Name the results `Name_basecolor.png` and `Name_normal.png`. Do not smooth the mesh or bake a brand-new texture: that erased the face on the first attempt.
4. In Unity, `Buzz > Statues > Einstein: replace placeholder` swaps the scene's placeholder for the model (scale, pedestal height, collider, material). Copy that menu entry for another statue.
5. `Buzz > Tour > Wire Einstein scene into the tour` shows how the map button, VR rig, exit button and build-list entry were added; reuse it for a new scene.
The model is a stylized AI reconstruction from photos, so its likeness and proportions are approximate. A real scan or a hand-sculpted model would be the next quality step.

## Building for Quest
Unity 2022.3, Android build target, **OpenXR** as the XR loader (see `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`; the old Oculus loader package is not installed and caused a flat, non-VR launch). Build and Run to a Quest 3 over USB with developer mode on. The first time Speak is used, the headset asks to allow the microphone, then press Speak again.

## Known limitations and next steps
- Live answers and voice need the relay; the offline answers are limited to the preset questions, the rooms, and a few facts.
- The mascot model has not yet been approved by Georgia Tech.
- Ideas: spoken replies (text-to-speech), more info cards (for example Einstein, Rosa Parks), a Buzz change request through the contract process.
- The Android manifest only lists Quest 1, 2 and Pro as supported devices; Quest 3 works but the list could be updated.
