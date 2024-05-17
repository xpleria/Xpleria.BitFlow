// -------------------------------------------------------------------------------
// <copyright file="DbProvider`4.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.EFCore.Providers;

using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel;
using Xpleria.DataModel.Receivers;

/// <summary>
/// The base class for a data provider.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of the data the provider manages.</typeparam>
/// <typeparam name="TEntity">The type of the entity the provider manages.</typeparam>
/// <typeparam name="TTable">The type of the table class for the entity.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="DbProvider{TKey, TDataType, TEntity, TTable}"/> class.
/// </remarks>
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
public abstract class DbProvider<TKey, TDataType, TEntity, TTable>(IContainer container, ILogger<DbProvider<TKey, TDataType, TEntity, TTable>> logger)
    : DbProvider<TKey, TDataType, TEntity, TTable, IDataReceiver<TDataType>>(container, logger), IDbProvider<TKey, TDataType, TEntity>
    where TEntity : class, IBaseEntity<TKey>
    where TDataType : class, IDataModel<TKey>
    where TTable : IEntityTable<TKey, TEntity>
{
}