// -------------------------------------------------------------------------------
// <copyright file="DataStore`2.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel.Stores
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Text;

    /// <summary>
    /// The data store class.
    /// </summary>
    /// <typeparam name="TKey">The type of key to be used for the data store.</typeparam>
    /// <typeparam name="TValue">The of data to be stored.</typeparam>
    public class DataStore<TKey, TValue> : ConcurrentDictionary<TKey, TValue>, IDataStore<TKey, TValue>
        where TKey : notnull
    {
    }
}
