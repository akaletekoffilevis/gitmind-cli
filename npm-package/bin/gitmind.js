#!/usr/bin/env node
const { spawn } = require('child_process');
const args = process.argv.slice(2);

const child = spawn('gitmind', args, { stdio: 'inherit', shell: true });

child.on('close', (code) => {
    process.exit(code || 0);
});

child.on('error', (err) => {
    console.error('Failed to run gitmind:', err.message);
    console.error('Make sure .NET SDK is installed and gitmind tool is available.');
    console.error('Install manually: dotnet tool install --global GitMind.CLI');
    process.exit(1);
});