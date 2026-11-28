using Arcana.Core;
using Arcana.Server;
using Google.Cloud.Firestore;
using System.Net;
using System.Net.Http.Json;
using System.Security;

internal static class ManagementEmulatorTests
{
    public static async Task Run(FirestoreDb db, FirestoreAccountRepository repository, GameService game, Uri address, Func<string, Func<Task>, Task> test)
    {
        void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
        async Task Reject<T>(Func<Task> action) where T : Exception
        { try { await action(); throw new Exception("Operación inválida aceptada."); } catch (T) { } }
        await test("Gestión: Firebase, rol autoritativo, revisiones, anuncios y bloqueo de salas", async () =>
        {
            string uid = "management_" + Guid.NewGuid().ToString("N");
            var role = db.Collection("users").Document(uid).Collection("configuration").Document("account");
            var original = await repository.Availability();
            using var http = new HttpClient { BaseAddress = address };
            var publicSettings = await http.GetFromJsonAsync<GameAvailability>("game/availability", Protocol.Json);
            Check(publicSettings?.Valid == true, "No se puede consultar la configuración pública.");
            using var anonymous = await http.PostAsJsonAsync("account/management", original, Protocol.Json);
            Check(anonymous.StatusCode == HttpStatusCode.Unauthorized, "Se permite modificar sin sesión.");
            await Reject<SecurityException>(() => repository.UpdateAvailability(uid, original));
            await role.SetAsync(new Dictionary<string, object> { ["adsRemoved"] = true, ["previewUpdates"] = true });
            await Reject<SecurityException>(() => repository.UpdateAvailability(uid, original));
            await role.UpdateAsync("isAdmin", true);
            try
            {
                using var client = new AccountClient();
                var challenge = await client.BeginLogin(address.AbsoluteUri, CancellationToken.None);
                using var complete = await http.PostAsJsonAsync("account/login/" + challenge.Id + "/complete",
                    new LoginCompleteRequest("verified:" + uid, new Uri(challenge.Url).Query[5..]), Protocol.Json);
                complete.EnsureSuccessStatusCode(); await client.PollLogin(challenge, CancellationToken.None);
                var changed = await client.UpdateGameAvailability(original with { DisabledModes = [GameMode.Duel], DisabledMaps = [ArenaMapId.Classic],
                    Advertising = original.Advertising with { Enabled = false } });
                Check(changed.Revision == original.Revision + 1 && !changed.Advertising.Enabled, "No se guardó la revisión o la publicidad.");
                var persisted = await new FirestoreAccountRepository(db).Availability();
                Check(persisted.DisabledModes.SequenceEqual(changed.DisabledModes) && persisted.DisabledMaps.SequenceEqual(changed.DisabledMaps) &&
                    !(await repository.Advertising()).Enabled, "El cambio desapareció al crear otro repositorio.");
                await Reject<InvalidOperationException>(() => client.UpdateGameAvailability(original));
                Check(game.CreateRoom(new() { Name = "Bloqueada", Mode = GameMode.Warfare, Map = ArenaMapId.Classic }).Status == 403,
                    "El servidor admite una sala con un mapa desactivado.");
                var other = Enum.GetValues<ArenaMapId>().First(m => m != ArenaMapId.Classic && !ArenaMap.Get(m).IsPractice && ArenaMap.Get(m).SupportsMode(GameMode.Duel));
                Check(game.CreateRoom(new() { Name = "Bloqueada", Mode = GameMode.Duel, Map = other, MaxPlayers = 2 }).Status == 403,
                    "El servidor admite un modo desactivado.");
                Check(game.ListRooms().Rooms.All(r => changed.Allows(r.Mode, r.Map)), "Se listan salas desactivadas.");
                await role.UpdateAsync("isAdmin", false);
                await Reject<SecurityException>(() => repository.UpdateAvailability(uid, changed));
                await role.UpdateAsync("isAdmin", true);
                await repository.UpdateAdvertising(uid, new(true, changed.Advertising.Revision));
                await Reject<InvalidOperationException>(() => repository.UpdateAvailability(uid, changed));
            }
            finally
            {
                await role.UpdateAsync("isAdmin", true);
                var current = await repository.Availability();
                var restored = await repository.UpdateAvailability(uid, original with { Revision = current.Revision,
                    Advertising = original.Advertising with { Revision = current.Advertising.Revision } });
                game.ApplyAvailability(restored);
            }
        });
    }
}
