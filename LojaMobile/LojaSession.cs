using Loja.Core;

namespace LojaMobile;

public sealed class LojaSession
{
    private readonly Lazy<LojaStore> _store = new(() => new LojaStore(
        Path.Combine(FileSystem.Current.AppDataDirectory, "tde3-loja.db3")));

    public Task<T> BancoAsync<T>(Func<LojaStore, T> operacao) => Task.Run(() => operacao(_store.Value));
    public Task BancoAsync(Action<LojaStore> operacao) => Task.Run(() => operacao(_store.Value));
}
