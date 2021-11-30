// -------------------------------------------------------------------------------
// <copyright file="DataModel`1.cs" company="Xpleria.com">
//   Copyright (c) 2021 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------
namespace Xpleria.DataModel
{
    using System;

    /// <summary>
    /// The base class for a data model.
    /// </summary>
    /// <typeparam name="TKey">The type of the key.</typeparam>
    public abstract class DataModel<TKey> : BaseModel, IDataModel<TKey>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DataModel{TKey}"/> class.
        /// </summary>
        /// <param name="id">The id of the model object.</param>
        public DataModel(TKey id) => this.Id = id;

        /// <summary>
        /// Initializes a new instance of the <see cref="DataModel{TKey}"/> class.
        /// </summary>
        /// <param name="id">The unique identifier of the model.</param>
        /// <param name="lastUpdated">The timestamp at which the model was last updated.</param>
        protected DataModel(TKey id, DateTime lastUpdated)
            : base(lastUpdated) => this.Id = id;

        /// <inheritdoc/>
        public TKey Id { get; set; }
    }
}
