const { execSync } = require('child_process');

try {
    // Check if gitmind is already available
    execSync('gitmind --version', { stdio: 'ignore' });
    console.log('GitMind CLI is already installed.');
} catch {
    console.log('Installing GitMind CLI via .NET tool...');
    try {
        execSync('dotnet tool install --global GitMind.CLI', { stdio: 'inherit' });
        console.log('GitMind CLI installed successfully.');
    } catch (err) {
        console.warn('Could not install .NET tool automatically.');
        console.warn('Please install manually: dotnet tool install --global GitMind.CLI');
        console.warn('Or download from: https://github.com/gitmind/gitmind-cli/releases');
    }
}