using Microsoft.EntityFrameworkCore;
using ChatBotProject.Models;

namespace ChatBotProject.Data
{
    public class UygulamaDbContext : DbContext
    {
        public UygulamaDbContext(DbContextOptions<UygulamaDbContext> options)
            : base(options)
        {
        }

        public DbSet<Rezervasyon> Rezervasyonlar { get; set; } = null!;
    }
}