import React from 'react';

export default function Commands() {
  const commands = [
    { cmd: 'gitmind', desc: 'Interactive mode (menu)' },
    { cmd: 'gitmind init', desc: 'Initialize .gitmind config' },
    { cmd: 'gitmind config show/set', desc: 'Manage configuration' },
    { cmd: 'gitmind status', desc: 'Show repository status' },
    { cmd: 'gitmind diff [--staged]', desc: 'Show changes' },
    { cmd: 'gitmind stage <files> [--all]', desc: 'Stage files' },
    { cmd: 'gitmind commit [-m msg] [--ai] [-y]', desc: 'Create commit' },
    { cmd: 'gitmind analyze [--staged]', desc: 'AI analysis of changes' },
    { cmd: 'gitmind auto [--dry-run] [-y]', desc: 'Automated workflow' },
    { cmd: 'gitmind sync status/push/pull', desc: 'Synchronization' },
    { cmd: 'gitmind push / pull', desc: 'Push/Pull directly' },
    { cmd: 'gitmind undo staging/commit/last', desc: 'Undo operations' },
    { cmd: 'gitmind history [-n N]', desc: 'Commit history' },
    { cmd: 'gitmind pr analyze/generate/create', desc: 'Pull Request management' },
    { cmd: 'gitmind update [--check]', desc: 'Check for updates' },
    { cmd: 'gitmind branch ...', desc: 'Branch management' },
    { cmd: 'gitmind remote ...', desc: 'Remote management' },
  ];

  return (
    <div>
      <h1>Commands</h1>
      <table>
        <thead><tr><th>Command</th><th>Description</th></tr></thead>
        <tbody>
          {commands.map((c, i) => (
            <tr key={i}><td><code>{c.cmd}</code></td><td>{c.desc}</td></tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}