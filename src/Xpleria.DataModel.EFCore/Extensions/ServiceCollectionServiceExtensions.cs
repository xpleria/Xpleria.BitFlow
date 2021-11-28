// -------------------------------------------------------------------------------
// <copyright file="ServiceCollectionServiceExtensions.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.EFCore.DependencyInjection
{
    using System;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.DependencyInjection;
    using Xpleria.DataModel.EFCore.Config;

    /// <summary>
    /// Extension methods for adding services to an Microsoft.Extensions.DependencyInjection.IServiceCollection.
    /// </summary>
    public static class ServiceCollectionServiceExtensions
    {
        /// <summary>
        /// Adds a transient service of the specified <seealso cref="DbContext"/> type. This requires an
        /// implementation of <see cref="IDatabaseConfig"/> and <see cref="IDbSelector"/> to be registered.
        /// </summary>
        /// <typeparam name="TDbContext">The context of the database.</typeparam>
        /// <param name="services">The Microsoft.Extensions.DependencyInjection.IServiceCollection to add the service to.</param>
        /// <param name="createDbContextInstance">A function that creates and returns an instance of the DbContext.</param>
        /// <returns>A reference to this instance after the operation has completed.</returns>
        public static IServiceCollection AddDbContext<TDbContext>(this IServiceCollection services, Func<DbContextOptionsBuilder, TDbContext> createDbContextInstance)
            where TDbContext : DbContext
        {
            services.AddScoped(s =>
            {
                var databaseConfig = s.GetService<IDatabaseConfig>();
                if (databaseConfig == null)
                {
                    throw new InvalidOperationException($"No service registered for {typeof(IDatabaseConfig).FullName}");
                }

                var dbContextOptions = new DbContextOptionsBuilder<TDbContext>();
                var dbSelector = s.GetService<IDbSelector>();
                if (dbSelector == null)
                {
                    throw new InvalidOperationException($"No service registered for {typeof(IDbSelector).FullName}");
                }

                dbSelector.SelectDatabase(dbContextOptions, databaseConfig);
                return createDbContextInstance(dbContextOptions);
            });

            return services;
        }
    }
}
