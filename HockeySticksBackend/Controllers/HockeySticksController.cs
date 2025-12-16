// ----------------------------------------------------------------------------------
// ARCHIVO: HockeySticksController.cs
// DESCRIPCIÓN: API REST DE PRODUCTOS.
// Endpoints estándar (GET, POST, PUT, DELETE) para gestionar el inventario.
// Utiliza el Repositorio para no depender directamente de la base de datos de estos métodos.
// ----------------------------------------------------------------------------------
using HockeySticksBackend.Models;
using HockeySticksBackend.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HockeySticksBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class HockeySticksController : ControllerBase
    {
        private readonly IHockeyStickRepository _repository;

        public HockeySticksController(IHockeyStickRepository repository)
        {
            _repository = repository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<HockeyStick>>> GetHockeySticks()
        {
            var sticks = await _repository.GetAllAsync();
            return Ok(sticks);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<HockeyStick>> GetHockeyStick(int id)
        {
            var stick = await _repository.GetByIdAsync(id);
            if (stick == null)
            {
                return NotFound();
            }
            return Ok(stick);
        }

        [HttpPost]
        public async Task<ActionResult<HockeyStick>> PostHockeyStick(HockeyStick hockeyStick)
        {
            await _repository.AddAsync(hockeyStick);
            return CreatedAtAction(nameof(GetHockeyStick), new { id = hockeyStick.Id }, hockeyStick);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutHockeyStick(int id, HockeyStick hockeyStick)
        {
            if (id != hockeyStick.Id)
            {
                return BadRequest();
            }

            await _repository.UpdateAsync(hockeyStick);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteHockeyStick(int id)
        {
            await _repository.DeleteAsync(id);
            return NoContent();
        }
    }
}
