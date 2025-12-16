using HockeySticksBackend.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HockeySticksBackend.Persistence
{
    public interface IHockeyStickRepository
    {
        Task<IEnumerable<HockeyStick>> GetAllAsync();
        Task<HockeyStick?> GetByIdAsync(int id);
        Task AddAsync(HockeyStick hockeyStick);
        Task UpdateAsync(HockeyStick hockeyStick);
        Task DeleteAsync(int id);
        Task AddRangeAsync(IEnumerable<HockeyStick> hockeySticks); // For initial loading
    }
}
