using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AIEmergencyNavigation.Areas.Identity.Data;
using AIEmergencyNavigation.Models;

namespace AIEmergencyNavigation.Data
{
    public class ApplicationDbContext : IdentityDbContext<AIEmergencyNavigationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<EmergencyReports> EmergencyReports { get; set; }


        public DbSet<RouteSuggestion> RouteSuggestions { get; set; }
        public DbSet<RouteHistory> RouteHistories { get; set; }
        



       /* public DbSet<RouteSuggestion> RouteSuggestionInputs { get; set; }*/ // ✅ Fixed name & structure
        //public object RouteHistory { get; internal set; }
        public DbSet<RouteHistory> RouteHistory { get; set; }
        public DbSet<AIActivityLog> AIActivityLogs { get; set; }
       

        public DbSet<TaskModel> Tasks { get; set; }

        public DbSet<EmergencyCenter> EmergencyCenters { get; set; }


        //public object RouteSuggestionInput { get; internal set; }
    }
}
