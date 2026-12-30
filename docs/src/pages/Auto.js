import React from 'react';

export default function Auto() {
  return (
    <div>
      <h1>Auto Workflow</h1>
      <p>The <code>gitmind auto</code> command runs the complete workflow:</p>
      <ol>
        <li>Detect repository</li>
        <li>Analyze changes</li>
        <li>Security scan (sensitive files)</li>
        <li>Generate commit message with AI</li>
        <li>Stage and commit</li>
        <li>Push (optional)</li>
      </ol>
      <h2>Usage</h2>
      <pre><code># Preview without making changes
gitmind auto --dry-run

# Run fully automated (no prompts)
gitmind auto -y

# Interactive mode
gitmind auto</code></pre>
    </div>
  );
}