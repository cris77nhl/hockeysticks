// ----------------------------------------------------------------------------------
// ARCHIVO: MySqlUserRepository.cs
// DESCRIPCIÓN: ACCESO A DATOS DE USUARIOS.
// Valida las credenciales (Username/Password) contra la base de datos MySQL
// para permitir el Login.
// ----------------------------------------------------------------------------------
using HockeySticksBackend.Models;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;

namespace HockeySticksBackend.Persistence
{
    public class MySqlUserRepository : IUserRepository
    {
        private readonly string _connectionString;

        public MySqlUserRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("MySql");
        }

        public async Task<User?> GetUserAsync(string username, string password)
        {
            using (var connection = new MySqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                // WARNING: Plain text password check as per current setup (should be hashed in production!)
                var query = "SELECT Id, Username, Role FROM users WHERE Username = @username AND Password = @password";
                
                using (var command = new MySqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    command.Parameters.AddWithValue("@password", password);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new User
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Username = reader["Username"].ToString(),
                                Role = reader["Role"].ToString(),
                                Password = "" // Don't return password
                            };
                        }
                    }
                }
            }
            return null;
        }
    }
}
