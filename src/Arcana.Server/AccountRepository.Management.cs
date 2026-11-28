using Arcana.Core;
using Google.Cloud.Firestore;
using System.Security;

namespace Arcana.Server;

public sealed partial class FirestoreAccountRepository
{
    private DocumentReference AvailabilityDocument => database.Collection("gameConfig").Document("availability");
    private static GameAvailability ReadAvailability(DocumentSnapshot snapshot, AdvertisingSettings advertising)
    {
        var value = (snapshot.Exists ? FirestoreData.Read<GameAvailability>(snapshot) : new()) with { Advertising = advertising };
        if (!value.Valid) throw new InvalidDataException("Configuración de juego inválida.");
        return value;
    }
    public Task<GameAvailability> Availability(CancellationToken token = default) => database.RunTransactionAsync(async tx =>
    {
        var availability = await tx.GetSnapshotAsync(AvailabilityDocument, token);
        var advertising = ReadAdvertising(await tx.GetSnapshotAsync(AdvertisingDocument, token));
        return ReadAvailability(availability, advertising);
    }, cancellationToken: token);

    public Task<GameAvailability> UpdateAvailability(string uid, GameAvailability update, CancellationToken token = default)
    {
        if (update?.Valid != true) throw new ArgumentException("Configuración de juego inválida.");
        return database.RunTransactionAsync(async tx =>
        {
            var access = await tx.GetSnapshotAsync(AccountConfigurationDocument(uid), token);
            if (!access.Exists || !FirestoreData.Read<AccountAccess>(access).IsAdmin)
                throw new SecurityException("Solo la administración puede gestionar el juego.");
            var saved = await tx.GetSnapshotAsync(AvailabilityDocument, token);
            var ads = ReadAdvertising(await tx.GetSnapshotAsync(AdvertisingDocument, token));
            var current = ReadAvailability(saved, ads);
            if (update.Revision != current.Revision || update.Advertising.Revision != ads.Revision)
                throw new InvalidOperationException("La configuración ha cambiado. Recarga antes de guardar.");
            var next = update with { Revision = checked(current.Revision + 1),
                DisabledModes = update.DisabledModes.Order().ToArray(), DisabledMaps = update.DisabledMaps.Order().ToArray(),
                Advertising = new(update.Advertising.Enabled, checked(ads.Revision + 1)) };
            var data = FirestoreData.Map(next); data.Remove("advertising");
            data["updatedBy"] = uid; data["updatedAt"] = FieldValue.ServerTimestamp;
            var advertising = FirestoreData.Map(next.Advertising);
            advertising["updatedBy"] = uid; advertising["updatedAt"] = FieldValue.ServerTimestamp;
            tx.Set(AvailabilityDocument, data); tx.Set(AdvertisingDocument, advertising);
            return next;
        }, cancellationToken: token);
    }
}
