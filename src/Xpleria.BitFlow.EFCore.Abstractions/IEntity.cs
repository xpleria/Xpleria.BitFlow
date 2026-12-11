// -------------------------------------------------------------------------------
// <copyright file="IEntity.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.BitFlow.EFCore;

using System;

/// <summary>
/// An interface for a database entity.
/// </summary>
public interface IEntity : IEntity<Guid>
{
}
