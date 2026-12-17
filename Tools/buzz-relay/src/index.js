// Buzz relay: keeps the Anthropic API key off the headset and turns mic audio into text.
//   POST /ask         body = an Anthropic Messages API request; forwarded with the secret key
//   POST /transcribe  body = a WAV file; returns { text } using Cloudflare Workers AI (Whisper)
//   POST /speak       body = { text }; returns an MP3 of Buzz's voice using Workers AI (Deepgram Aura-2)
// Both require the header  x-buzz-token: <BUZZ_TOKEN>  (a shared secret set with `wrangler secret put`).

const JSON_HEADERS = { "content-type": "application/json" };

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    if (request.method !== "POST") return new Response("Buzz relay is running.", { status: 200 });
    if (!env.BUZZ_TOKEN || request.headers.get("x-buzz-token") !== env.BUZZ_TOKEN)
      return new Response(JSON.stringify({ error: "unauthorized" }), { status: 401, headers: JSON_HEADERS });

    if (url.pathname === "/ask") {
      const body = await request.json();
      body.max_tokens = Math.min(body.max_tokens || 2000, 3000);   // keep a runaway request cheap
      const upstream = await fetch("https://api.anthropic.com/v1/messages", {
        method: "POST",
        headers: {
          "content-type": "application/json",
          "x-api-key": env.ANTHROPIC_API_KEY,
          "anthropic-version": "2023-06-01",
        },
        body: JSON.stringify(body),
      });
      return new Response(upstream.body, { status: upstream.status, headers: JSON_HEADERS });
    }

    if (url.pathname === "/transcribe") {
      const audio = new Uint8Array(await request.arrayBuffer());
      if (audio.length < 1000 || audio.length > 2_000_000)
        return new Response(JSON.stringify({ error: "bad audio size" }), { status: 400, headers: JSON_HEADERS });
      const result = await env.AI.run("@cf/openai/whisper", { audio: [...audio] });
      return new Response(JSON.stringify({ text: (result.text || "").trim() }), { headers: JSON_HEADERS });
    }

    if (url.pathname === "/speak") {
      try {
        const { text } = await request.json();
        const say = String(text || "").trim().slice(0, 700);
        if (!say) return new Response(JSON.stringify({ error: "no text" }), { status: 400, headers: JSON_HEADERS });
        const result = await env.AI.run("@cf/deepgram/aura-2-en", { text: say, speaker: "apollo", encoding: "mp3" });
        // Aura-2 returns an audio stream; also accept base64 ({ audio } or a plain string) and raw bytes.
        let bytes;
        if (typeof result === "string" || (result && typeof result.audio === "string")) {
          const bin = atob(typeof result === "string" ? result : result.audio);
          bytes = new Uint8Array(bin.length);
          for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
        } else if (result instanceof ReadableStream) {
          bytes = new Uint8Array(await new Response(result).arrayBuffer());
        } else if (result instanceof ArrayBuffer || ArrayBuffer.isView(result)) {
          bytes = new Uint8Array(result.buffer || result);
        } else {
          return new Response(JSON.stringify({ error: "unexpected tts result", keys: Object.keys(result || {}) }), { status: 502, headers: JSON_HEADERS });
        }
        return new Response(bytes, { headers: { "content-type": "audio/mpeg" } });
      } catch (e) {
        return new Response(JSON.stringify({ error: String(e && e.message || e) }), { status: 500, headers: JSON_HEADERS });
      }
    }

    return new Response("not found", { status: 404 });
  },
};
