// ----------------------------------------------------------------------------------
// ARCHIVO: MySqlHockeyStickRepository.cs
// DESCRIPCIÓN: ACCESO A DATOS (DAL).
// Implementa el PATRÓN REPOSITORIO para la tabla HockeySticks.
// Usa ADO.NET puro (MySqlConnection, MySqlCommand) para ejecutar consultas SQL
// directas, maximizando el control y rendimiento.
// ----------------------------------------------------------------------------------
using HockeySticksBackend.Models;
using MySql.Data.MySqlClient;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace HockeySticksBackend.Persistence
{
    public class MySqlHockeyStickRepository : IHockeyStickRepository
    {
        private readonly string _connectionString;

        public MySqlHockeyStickRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        private IDbConnection CreateConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        public async Task<IEnumerable<HockeyStick>> GetAllAsync()
        {
            var list = new List<HockeyStick>();
            using (var connection = (MySqlConnection)CreateConnection())
            {
                await connection.OpenAsync();
                using (var command = new MySqlCommand("SELECT * FROM HockeySticks", connection))
                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        list.Add(MapToHockeyStick(reader));
                    }
                }
            }
            return list;
        }

        public async Task<HockeyStick?> GetByIdAsync(int id)
        {
            using (var connection = (MySqlConnection)CreateConnection())
            {
                await connection.OpenAsync();
                using (var command = new MySqlCommand("SELECT * FROM HockeySticks WHERE Id = @Id", connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapToHockeyStick(reader);
                        }
                    }
                }
            }
            return null;
        }

        public async Task AddAsync(HockeyStick hockeyStick)
        {
            using (var connection = (MySqlConnection)CreateConnection())
            {
                await connection.OpenAsync();
                var query = "INSERT INTO HockeySticks (Brand, Model, Price, Flex, Curve, Hand, Kickpoint, Category) VALUES (@Brand, @Model, @Price, @Flex, @Curve, @Hand, @Kickpoint, @Category)";
                using (var command = new MySqlCommand(query, connection))
                {
                    AddParameters(command, hockeyStick);
                    await command.ExecuteNonQueryAsync();
                    hockeyStick.Id = (int)command.LastInsertedId;
                }
            }
        }

        public async Task UpdateAsync(HockeyStick hockeyStick)
        {
            using (var connection = (MySqlConnection)CreateConnection())
            {
                await connection.OpenAsync();
                var query = "UPDATE HockeySticks SET Brand = @Brand, Model = @Model, Price = @Price, Flex = @Flex, Curve = @Curve, Hand = @Hand, Kickpoint = @Kickpoint, Category = @Category WHERE Id = @Id";
                using (var command = new MySqlCommand(query, connection))
                {
                    AddParameters(command, hockeyStick);
                    command.Parameters.AddWithValue("@Id", hockeyStick.Id);
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task DeleteAsync(int id)
        {
            using (var connection = (MySqlConnection)CreateConnection())
            {
                await connection.OpenAsync();
                using (var command = new MySqlCommand("DELETE FROM HockeySticks WHERE Id = @Id", connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    await command.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task AddRangeAsync(IEnumerable<HockeyStick> hockeySticks)
        {
            // For simplicity, inserting one by one. In production, use bulk insert.
            foreach (var stick in hockeySticks)
            {
                await AddAsync(stick);
            }
        }

        private HockeyStick MapToHockeyStick(System.Data.Common.DbDataReader reader)
        {
            return new HockeyStick
            {
                Id = reader.GetInt32("Id"),
                Brand = reader.GetString("Brand"),
                Model = reader.GetString("Model"),
                Price = reader.GetDecimal("Price"),
                Flex = reader.GetInt32("Flex"),
                Curve = reader.GetString("Curve"),
                Hand = reader.GetString("Hand"),
                Kickpoint = reader["Kickpoint"] != DBNull.Value ? reader.GetString("Kickpoint") : "Unknown",
                Category = reader["Category"] != DBNull.Value ? reader.GetString("Category") : "Senior"
            };
        }

        private void AddParameters(MySqlCommand command, HockeyStick stick)
        {
            command.Parameters.AddWithValue("@Brand", stick.Brand);
            command.Parameters.AddWithValue("@Model", stick.Model);
            command.Parameters.AddWithValue("@Price", stick.Price);
            command.Parameters.AddWithValue("@Flex", stick.Flex);
            command.Parameters.AddWithValue("@Curve", stick.Curve);
            command.Parameters.AddWithValue("@Hand", stick.Hand);
            command.Parameters.AddWithValue("@Kickpoint", stick.Kickpoint);
            command.Parameters.AddWithValue("@Category", stick.Category);
        }
    }
}
