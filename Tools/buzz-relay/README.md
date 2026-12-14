# Buzz relay (Cloudflare Worker)

Lets the Quest headset get live Claude answers and speech-to-text without storing an API key in the app.

Accounts needed: an Anthropic (Claude API) account with an API key, and a free Cloudflare account. Full guide: `Docs/Buzz-Handoff.md`.

## Deploy (once)
```
cd Tools/buzz-relay
npx wrangler login
npx wrangler secret put ANTHROPIC_API_KEY     # paste your Anthropic key
npx wrangler secret put BUZZ_TOKEN            # make up a long random string
npx wrangler deploy                           # prints https://buzz-relay.<you>.workers.dev
```

## Point the app at it
Create `Assets/Resources/Buzz/BuzzRelay.txt` (it is git-ignored, so it is never committed) with two lines:
```
https://buzz-relay.<you>.workers.dev
<the same BUZZ_TOKEN>
```
Then rebuild the app.

Endpoints: `/ask` (Claude), `/transcribe` (speech to text), `/speak` (text to speech, returns MP3). All need the `x-buzz-token` header.
