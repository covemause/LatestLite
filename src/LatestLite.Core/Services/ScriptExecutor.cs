using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace LatestLite.Core.Services
{
    public class ScriptExecutor
    {
        /// <summary>
        /// PowerShellスクリプトを実行し、標準出力を受け取ります。
        /// </summary>
        /// <param name="scriptPath">実行する.ps1スクリプトファイルパス</param>
        /// <param name="arguments">スクリプト引数</param>
        /// <returns>標準出力のテキスト結果</returns>
        public async Task<string> ExecutePowerShellScriptAsync(string scriptPath, string arguments)
        {
            if (!File.Exists(scriptPath))
            {
                throw new FileNotFoundException("Script file not found.", scriptPath);
            }

            // 引数のエスケープ等を安全に行う
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" {arguments}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var process = new Process { StartInfo = startInfo })
            {
                process.Start();

                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                await Task.Run(() => process.WaitForExit());

                if (process.ExitCode != 0)
                {
                    throw new Exception($"Script exited with code {process.ExitCode}. Error: {error.Trim()}");
                }

                return output.Trim();
            }
        }
    }
}
