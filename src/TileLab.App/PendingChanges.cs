namespace TileLab.App;

internal static class PendingChanges
{
    internal static async Task<bool> Resolve(bool dirty, Func<Task<int>> choose, Func<Task> save)
    {
        if (!dirty) return true;
        var choice = await choose();
        if (choice == 0) await save();
        return choice is 0 or 1;
    }
}
