using HockeySticksBackend.Models;
using System.Threading.Tasks;

namespace HockeySticksBackend.Persistence
{
    public interface IUserRepository
    {
        Task<User?> GetUserAsync(string username, string password);
    }
}
