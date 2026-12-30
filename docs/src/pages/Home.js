import React from 'react';

export default function Home() {
  return (
    <div>
      <h1>GitMind CLI</h1>
      <p style={{fontSize: '1.2em', color: '#8b949e'}}>AI-Powered Git Workflow Automation</p>
      <div>
        <span className="badge">v1.2.0</span>
        <span className="badge">.NET 10</span>
        <span className="badge">Multi-platform</span>
        <span className="badge">AI-Powered</span>
      </div>

      <h2>Installation</h2>
      <h3>Via .NET Tool</h3>
      <pre><code>dotnet tool install --global GitMind.CLI
gitmind --version</code></pre>
      <h3>Via npm</h3>
      <pre><code>npm install -g @akaletekoffilevis/gitmind-cli
gitmind --version</code></pre>

      <h2>Quick Start</h2>
      <pre><code>cd your-project
gitmind init
gitmind config set ai.api_key YOUR_GEMINI_KEY
gitmind auto</code></pre>

      <h2>Features</h2>
      <ul>
        <li>🤖 AI-powered commit message generation</li>
        <li>📊 Intelligent change analysis</li>
        <li>🔒 Security scanning for sensitive files</li>
        <li>🔄 Automated Git workflow (auto)</li>
        <li>🌿 Branch management</li>
        <li>🌐 Remote synchronization</li>
        <li>📝 Pull Request creation with AI</li>
        <li>↩️ Undo operations</li>
        <li>📈 Commit history</li>
        <li>🔧 Multi-provider AI (Gemini, OpenAI, Anthropic)</li>
      </ul>
    </div>
  );
}