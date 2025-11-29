namespace MikeyFriedChicken.WebAPI.FireForgetRepository.Database;

public interface IFireForgetRepositoryHandler
{
    void Execute(Func<IRepository, CancellationToken, Task> databaseWork);
}
