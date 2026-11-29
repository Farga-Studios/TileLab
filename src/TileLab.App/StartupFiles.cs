using System.IO.Pipes;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Avalonia.Threading;
namespace TileLab.App;

public static class StartupFiles
{
    public static string? Parse(IEnumerable<string> args) => args.Where(x => !x.StartsWith("--", StringComparison.Ordinal))
        .Where(x => x.EndsWith(".tlproj", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".tilelab.json", StringComparison.OrdinalIgnoreCase))
        .Select(Path.GetFullPath).FirstOrDefault();
    internal static string Scope => "TileLab-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.UserDomainName + "/" + Environment.UserName)))[..24];
    internal static bool Forward(string file)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", Scope, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(1500); var bytes = Encoding.UTF8.GetBytes(file);
            using var writer = new BinaryWriter(client); writer.Write(bytes.Length); writer.Write(bytes); return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException) { return false; }
    }
    internal static async Task Listen(Func<string, Task> open, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                string file;
                using (var pipe = new NamedPipeServerStream(Scope, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
                {
                    await pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token); timeout.CancelAfter(3000);
                    var prefix = new byte[4]; await pipe.ReadExactlyAsync(prefix, timeout.Token).ConfigureAwait(false);
                    int n = BinaryPrimitives.ReadInt32LittleEndian(prefix); if (n is < 0 or > 32768) continue;
                    var bytes = new byte[n]; await pipe.ReadExactlyAsync(bytes, timeout.Token).ConfigureAwait(false);
                    file = Encoding.UTF8.GetString(bytes);
                }
                if (file.Length == 0 || Parse([file]) != null) await Dispatcher.UIThread.InvokeAsync(() => open(file));
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { continue; }
            catch (OperationCanceledException) { return; }
            catch (IOException) { if (!token.IsCancellationRequested) await Task.Delay(100).ConfigureAwait(false); }
            catch (ArgumentException) { continue; }
        }
    }
}
