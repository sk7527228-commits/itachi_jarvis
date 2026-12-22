# Changelog

Versions follow [Semantic Versioning](https://semver.org).

## Unreleased

- The deep path can now search the web itself (`web_search`, keyless DuckDuckGo) and read the results with `web_read`, so prices, scores and today's events are looked up instead of guessed.
- Fast-path sums now convert units exactly: length, mass, time, data, volume, energy and temperature ("10 km to miles", "37°C to Fahrenheit", "1 GB in MB").
- The phone node can be deployed on Vercel as well as Cloudflare, from the same `cloud/core.js`: `api/index.js` stores in Upstash Redis (or Vercel KV) and the page is served from `public/`. The Cloudflare worker keeps working unchanged.

## 0.9.0, December 2026

First public version.

- Talk or type in English, Hindi and Hinglish, with an optional wake word.
- Day planning, reminders, memory, research with sources, and visual explanations.
- Opens apps and files, controls media, and presses buttons in other windows, under a permission system with a full record and an emergency stop.
- Choice of AI: Gemini, OpenAI, Anthropic, OpenRouter, Groq, any OpenAI-format server, or an offline model.
- Offline voice, hearing and AI models, downloaded inside the app and checked before use.
- Installer for Windows 11 and Windows 10 (version 2004 or newer). Not yet tested on a real Windows 10 PC.
- An original eye design as an alternative to the default one.
