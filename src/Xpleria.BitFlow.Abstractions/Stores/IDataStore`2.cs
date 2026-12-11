// -------------------------------------------------------------------------------
// <copyright file="IDataStore`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Stores;

using System.Collections.Generic;

/// <summary>
/// An interface for a data store.
/// </summary>
/// <typeparam name="TKey">The type of key to be used for the data store.</typeparam>
/// <typeparam name="TValue">The of data to be stored.</typeparam>
public interface IDataStore<TKey, TValue> : IDictionary<TKey, TValue>
    where TKey : notnull
{
}
