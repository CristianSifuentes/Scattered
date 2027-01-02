using Musa.Shared.Secrets.Extensions;
using Microsoft.Extensions.Options;
using VaultSharp;
using VaultSharp.V1.AuthMethods.Token;
using VaultSharp.V1.Commons;
using VaultSharp.V1.SecretsEngines;

namespace Musa.Shared.Secrets;

public interface ISecretManager
{
    Task<T> Get<T>(string path) where T : new();
    Task<UsernamePasswordCredentials> GetRabbitMQCredentials(string roleName);
}
