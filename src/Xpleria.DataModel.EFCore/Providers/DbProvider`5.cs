// -------------------------------------------------------------------------------
// <copyright file="DbProvider`5.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.EFCore.Providers;

using Lamar;
using Microsoft.Extensions.Logging;
using Xpleria.DataModel;
using Xpleria.DataModel.Receivers;
using Xpleria.DataModel.StateProviders;

/// <summary>
/// The base class for a data provider.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TDataType">The type of the data the provider manages.</typeparam>
/// <typeparam name="TEntity">The type of the entity the provider manages.</typeparam>
/// <typeparam name="TTable">The type of the table class for the entity.</typeparam>
/// <typeparam name="TReceiver">The type of the receiver for the data type.</typeparam>
/// <remarks>
/// Initializes a new instance of the <see cref="DbProvider{TKey, TDataType, TEntity, TTable, TReceiver}"/> class.
/// </remarks>
/// <param name="container">The IoC Container.</param>
/// <param name="logger">The logging service.</param>
public abstract class DbProvider<TKey, TDataType, TEntity, TTable, TReceiver>(IContainer container, ILogger<DbProvider<TKey, TDataType, TEntity, TTable, TReceiver>> logger)
    : DbProvider<TKey, TDataType, TEntity, TTable, TReceiver, IStateProvider<TDataType>>(container, logger), IDbProvider<TKey, TDataType, TEntity>
    where TEntity : class, IBaseEntity<TKey>
    where TDataType : class, IDataModel<TKey>
    where TTable : IEntityTable<TKey, TEntity>
    where TReceiver : IDataReceiver<TDataType>
{
}