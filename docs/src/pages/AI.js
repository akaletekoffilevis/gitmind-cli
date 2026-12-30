import React from 'react';

export default function AI() {
  return (
    <div>
      <h1>AI Providers</h1>
      <p>GitMind supports multiple AI providers:</p>
      <div className="card">
        <h4>Gemini (Google)</h4>
        <p>Default provider. Get API key from <a href="https://aistudio.google.com">Google AI Studio</a>.</p>
        <pre><code>gitmind config set ai.provider gemini
gitmind config set ai.api_key YOUR_KEY</code></pre>
      </div>
      <div className="card">
        <h4>OpenAI</h4>
        <p>Get API key from <a href="https://platform.openai.com">OpenAI Platform</a>.</p>
        <pre><code>gitmind config set ai.provider openai
gitmind config set ai.api_key YOUR_KEY</code></pre>
      </div>
      <div className="card">
        <h4>Anthropic (Claude)</h4>
        <p>Get API key from <a href="https://console.anthropic.com">Anthropic Console</a>.</p>
        <pre><code>gitmind config set ai.provider anthropic
gitmind config set ai.api_key YOUR_KEY</code></pre>
      </div>
    </div>
  );
}