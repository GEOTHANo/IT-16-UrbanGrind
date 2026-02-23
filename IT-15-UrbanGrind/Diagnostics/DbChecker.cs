using System;
using System.Linq;
using System.Collections.Generic;
using IT_15_UrbanGrind.Data;
using IT_15_UrbanGrind.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text;

namespace IT_15_UrbanGrind.Diagnostics
{
    public class DbChecker
    {
        public static void Check(IServiceProvider serviceProvider)
        {
            using (var scope = serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var output = new StringBuilder();

                output.AppendLine("--- CHECK CONSTRAINTS ---");
                try 
                {
                    using (var command = context.Database.GetDbConnection().CreateCommand())
                    {
                        command.CommandText = "SELECT cc.name, cc.definition FROM sys.check_constraints cc INNER JOIN sys.tables t ON cc.parent_object_id = t.object_id WHERE t.name = 'SystemUser'";
                        context.Database.OpenConnection();
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                output.AppendLine($"Name: {reader.GetString(0)}, Definition: {reader.GetString(1)}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    output.AppendLine("Error fetching constraints: " + ex.Message);
                }

                output.AppendLine("\n--- SYSTEM USERS (Existing Roles) ---");
                try
                {
                    var roles = context.SystemUsers.Select(u => u.Role).Distinct().ToList();
                    output.AppendLine("Roles in DB: " + string.Join(", ", roles));
                    
                    var firstUser = context.SystemUsers.FirstOrDefault();
                    if (firstUser != null)
                    {
                        output.AppendLine($"Sample User: {firstUser.Username}, Role: {firstUser.Role}, Status: {firstUser.Status}");
                    }
                }
                catch (Exception ex)
                {
                    output.AppendLine("Error fetching users: " + ex.Message);
                }

                System.IO.File.WriteAllText("db_diagnostic.txt", output.ToString());
            }
        }
    }
}
