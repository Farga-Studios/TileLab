using System.Globalization;
using TileLab.Lab;
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
if (args is ["persistencia"]) await PersistenceBench.Run();
else throw new ArgumentException("Uso: TileLab.Lab persistencia");
