// -------------------------------------------------------------------------------
// <copyright file="IFileDataProvider`2.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.Providers;

/// <summary>
/// A generic interface for a file Provider.
/// </summary>
/// <typeparam name="TKey">The type of key used by the model.</typeparam>
/// <typeparam name="TFileDataModel">The type of the file data model that the provider manages.</typeparam>
/// <remarks>
/// Read operations (<c>GetAllAsync</c>, <c>ExecuteQueryAsync</c>, <c>GetOneAsync</c>) are inherited from
/// <see cref="IReadOnlyDataProvider{TKey, TFileDataModel}"/>.
/// This interface adds only the file-system specific members.
/// </remarks>
public interface IFileDataProvider<TKey, TFileDataModel> : IFileDataProvider<TKey>, IReadOnlyDataProvider<TKey, TFileDataModel>
{
}
