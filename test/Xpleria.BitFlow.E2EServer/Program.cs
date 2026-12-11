// -------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Neil Patrao">
//   Copyright (c) Neil Patrao. Licensed under the MIT License.
// </copyright>
// -------------------------------------------------------------------------------
#pragma warning disable CS1591, SA1028, SA1128, SA1402, SA1502, SA1518, SA1600, SA1602, SA1633, SA1649, CA2007, VSTHRD200
#nullable enable
namespace Xpleria.BitFlow.E2EServer;

using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Xpleria.BitFlow.Providers;
using Xpleria.BitFlow.SignalR;
using Xpleria.BitFlow.StateProviders;
using Xpleria.BitFlow.Stores;

public static class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        var port = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("BITFLOW_E2E_PORT") ?? "0";
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Services.AddBitFlowHub<NoteHub, Note>();
        builder.Services.AddSingleton<DataStore<int, Note>>();
        builder.Services.AddSingleton<StateProvider<Note>>();
        builder.Services.AddSingleton<NoteProvider>();
        builder.Services.AddSingleton<IDataProvider<int, Note>>(sp => sp.GetRequiredService<NoteProvider>());
        builder.Services.AddSingleton<IReadOnlyDataProvider<int, Note>>(sp => sp.GetRequiredService<NoteProvider>());
        var app = builder.Build();
        app.MapBitFlowHub<NoteHub>("/hubs/notes");
        app.MapPost("/server-write", async (WriteRequest request, NoteProvider provider) =>
        {
            switch (request.Action)
            {
                case "add": await provider.AddAsync(request.Note); break;
                case "update":
                    if (!await provider.UpdateAsync(request.Note))
                    {
                        return Results.NotFound();
                    }

                    break;
                case "delete":
                    if (!await provider.DeleteAsync(request.Note.Id))
                    {
                        return Results.NotFound();
                    }

                    break;
                default: return Results.BadRequest();
            }

            return Results.Ok();
        });
        var provider = app.Services.GetRequiredService<NoteProvider>();
        await provider.AddAsync(new Note { Id = 1, Name = "seed", LastUpdated = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        await provider.FlushNotificationsAsync();
        await app.StartAsync();
        Console.WriteLine("LISTENING " + app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
        await app.WaitForShutdownAsync();
    }
}

public sealed class Note : DataModel<int>
{
    public Note() : base(0) { }

    public string Name { get; set; } = string.Empty;
}

public sealed record WriteRequest(string Action, Note Note);

public sealed class NoteHub : DataHub<int, Note>
{
    public NoteHub(IDataProvider<int, Note> provider, ILogger<ReadOnlyDataHub<int, Note>> logger) : base(provider, logger) { }
}

public sealed class NoteProvider : MemoryDataProvider<int, Note, HubBroadcastReceiver<NoteHub, Note>, DataStore<int, Note>, StateProvider<Note>>
{
    public NoteProvider(IServiceProvider services, ILogger<MemoryDataProvider<int, Note, HubBroadcastReceiver<NoteHub, Note>, DataStore<int, Note>, StateProvider<Note>>> logger) : base(services, logger) { }

    public override Task<int> AddAsync(Note dataObject, CancellationToken cancellationToken = default) =>
        dataObject.Id == 99 ? throw new InvalidOperationException("intentional failure") : base.AddAsync(dataObject, cancellationToken);
}
