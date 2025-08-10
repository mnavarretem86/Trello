using Microsoft.EntityFrameworkCore;

namespace Trello.Data
{
    public class ApplicationDbContext : DbContext
    {

       public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) 
        {
        }


    }
}
