using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using Avalonia.Threading;
namespace TileLab.App;

public static class StartupFiles
{
    public static string? Parse(IEnumerable<string> args) => args.Where(x => !x.StartsWith("--", StringComparison.Ordinal))
        .Where(x => x.EndsWith(".tlproj", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".tilelab.json", StringComparison.OrdinalIgnoreCase))
        .Select(Path.GetFullPath).FirstOrDefault();
    private static string Pipe => "TileLab-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.UserDomainName + "/" + Environment.UserName)))[..24];
    internal static bool Forward(string file)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", Pipe, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(350); using var writer = new BinaryWriter(client, Encoding.UTF8); writer.Write(file); return true;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException) { return false; }
    }
    internal static async Task Listen(Func<string, Task> open, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(Pipe, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(token).ConfigureAwait(false);
                using var reader = new BinaryReader(pipe, Encoding.UTF8);
                var n = reader.Read7BitEncodedInt(); if (n is <= 0 or > 32768) continue;
                var bytes = new byte[n]; await pipe.ReadExactlyAsync(bytes, token).ConfigureAwait(false);
                var file = Parse([Encoding.UTF8.GetString(bytes)]);
                if (file != null) await Dispatcher.UIThread.InvokeAsync(() => open(file));
            }
            catch (OperationCanceledException) { return; }
            catch (IOException) { await Task.Delay(250, token).ConfigureAwait(false); }
        }
    }
}
