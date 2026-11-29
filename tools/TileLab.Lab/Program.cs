using System.Globalization;
using TileLab.Core.Packing;
using TileLab.Infrastructure;
using TileLab.Lab;
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
try
{
    if (args is ["persistencia"]) await PersistenceBench.Run();
    else if (args is ["sinteticos"]) PackingBench.Synthetic();
    else if (args is ["reales", .. var inputs] && inputs.Length > 0) await PackingBench.Real(inputs);
    else if (args is ["atlas", var file, var size, .. var optional] && optional.Length <= 1)
        await PackingBench.Inspect(file, int.Parse(size), optional.Length == 0 ? new PackOptions().Heuristic : Enum.Parse<FitHeuristic>(optional[0], true));
    else if (args is ["migrar", var old, var target]) { using var session = await NativeProject.FromLegacy(old); await session.Save(target, session.Data, null); }
    else throw new ArgumentException("Uso: persistencia | sinteticos | reales <proyectos...> | migrar <heredado> <nuevo.tlproj> | atlas <proyecto> <tamaño> [ShortSide|LongSide|Area]");
}
catch (Exception e) { Console.Error.WriteLine(e.Message); Environment.ExitCode = 1; }
