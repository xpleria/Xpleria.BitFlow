// -------------------------------------------------------------------------------
// <copyright file="IEntity.cs" company="Xpleria.com">
//   Copyright (c) 2024 Xpleria.com. All rights reserved.
// </copyright>
// -------------------------------------------------------------------------------

namespace Xpleria.DataModel.EFCore;

using System;

/// <summary>
/// An interface for a database entity.
/// </summary>
public interface IEntity : IEntity<Guid>
{
}