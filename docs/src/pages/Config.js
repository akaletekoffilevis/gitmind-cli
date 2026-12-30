import React from 'react';

export default function Config() {
  return (
    <div>
      <h1>Configuration</h1>
      <p>Configuration is stored in a <code>.gitmind</code> file at the project root (like <code>.gitignore</code>).</p>
      <pre><code>{`{
  "ai": {
    "provider": "gemini",
    "language": "fr",
    "api_key": "",
    "model": ""
  },
  "commit": {
    "convention": "conventional",
    "max_length": 100
  },
  "workflow": {
    "mode": "hybrid",
    "auto_push": false,
    "confirm_commit": true,
    "confirm_push": true
  },
  "security": {
    "detect_secrets": true,
    "protect_force_push": true
  },
  "github": {
    "token": ""
  }
}`}</code></pre>
      <h2>Configuration Commands</h2>
      <pre><code>gitmind config show
gitmind config set ai.api_key YOUR_KEY
gitmind config set ai.provider openai
gitmind config set github.token YOUR_GITHUB_TOKEN</code></pre>
      <h2>Environment Variables</h2>
      <ul>
        <li><code>GEMINI_API_KEY</code> - Gemini API key</li>
        <li><code>OPENAI_API_KEY</code> - OpenAI API key</li>
        <li><code>ANTHROPIC_API_KEY</code> - Anthropic API key</li>
        <li><code>GITHUB_TOKEN</code> - GitHub token for PR creation</li>
      </ul>
    </div>
  );
}