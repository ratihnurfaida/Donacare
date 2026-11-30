using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Donacare.Data
{
    public class DonacareContextFactory : IDesignTimeDbContextFactory<DonacareContext>
    {
        public DonacareContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<DonacareContext>();

            var serverVersion = new MySqlServerVersion(new Version(8, 0, 30));
            optionsBuilder.UseMySql(
                "server=127.0.0.1;port=3306;database=db_donasi_kampus;user=root;password=;",
                serverVersion
            );

            return new DonacareContext(optionsBuilder.Options);
        }
    }
}
