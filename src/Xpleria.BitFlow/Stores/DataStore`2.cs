// -------------------------------------------------------------------------------
// <copyright file="DataStore`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Stores;

using System.Collections.Concurrent;

/// <summary>
/// The data store class.
/// </summary>
/// <typeparam name="TKey">The type of key to be used for the data store.</typeparam>
/// <typeparam name="TValue">The of data to be stored.</typeparam>
public class DataStore<TKey, TValue> : ConcurrentDictionary<TKey, TValue>, IDataStore<TKey, TValue>
    where TKey : notnull
{
}
