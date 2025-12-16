using HockeySticksBackend.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HockeySticksBackend.Persistence
{
    public class InMemoryHockeyStickRepository : IHockeyStickRepository
    {
        private readonly List<HockeyStick> _hockeySticks = new List<HockeyStick>();

        public Task<IEnumerable<HockeyStick>> GetAllAsync()
        {
            return Task.FromResult((IEnumerable<HockeyStick>)_hockeySticks);
        }

        public Task<HockeyStick?> GetByIdAsync(int id)
        {
            var stick = _hockeySticks.FirstOrDefault(h => h.Id == id);
            return Task.FromResult(stick);
        }

        public Task AddAsync(HockeyStick hockeyStick)
        {
            if (_hockeySticks.Any())
            {
                hockeyStick.Id = _hockeySticks.Max(h => h.Id) + 1;
            }
            else
            {
                hockeyStick.Id = 1;
            }
            _hockeySticks.Add(hockeyStick);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(HockeyStick hockeyStick)
        {
            var existing = _hockeySticks.FirstOrDefault(h => h.Id == hockeyStick.Id);
            if (existing != null)
            {
                existing.Brand = hockeyStick.Brand;
                existing.Model = hockeyStick.Model;
                existing.Price = hockeyStick.Price;
                existing.Flex = hockeyStick.Flex;
                existing.Curve = hockeyStick.Curve;
                existing.Hand = hockeyStick.Hand;
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id)
        {
            var existing = _hockeySticks.FirstOrDefault(h => h.Id == id);
            if (existing != null)
            {
                _hockeySticks.Remove(existing);
            }
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<HockeyStick> hockeySticks)
        {
            _hockeySticks.AddRange(hockeySticks);
            return Task.CompletedTask;
        }
    }
}
