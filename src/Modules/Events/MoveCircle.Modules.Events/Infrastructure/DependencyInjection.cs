using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Modules.Events.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace MoveCircle.Modules.Events.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddEventsModule(this IServiceCollection services, string connectionString)
        {
            services.AddDbContext<EventsDbContext>(options =>
                options.UseSqlServer(connectionString));

            return services;
        }
    }
}
