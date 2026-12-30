using System.Diagnostics;

namespace GitMind.Infrastructure.Git;

public class GitProcessRunner
{
    public async Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
        string args, string workingDir, CancellationToken cancellationToken = default)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = args,
                WorkingDirectory = workingDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            process.Start();

            var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);

            await process.WaitForExitAsync(cancellationToken);

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            return (process.ExitCode, stdout.Trim(), stderr.Trim());
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return (-1, string.Empty, "git not found on PATH. Please install Git.");
        }
    }
}