using VaultSharp.V1.SecretsEngines;

namespace Musa.Shared.Secrets;

public interface ISecretManager
{
    Task<T> Get<T>(string path) where T : new();
    Task<UsernamePasswordCredentials> GetRabbitMQCredentials(string roleName);
}
